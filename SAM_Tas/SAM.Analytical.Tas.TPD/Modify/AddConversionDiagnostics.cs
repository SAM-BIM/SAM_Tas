// SPDX-License-Identifier: LGPL-3.0-or-later
// Copyright (c) 2020–2026 Michal Dengusiak & Jakub Ziolkowski and contributors

using SAM.Analytical.Systems;
using SAM.Core;
using SAM.Core.Systems;
using SAM.Core.Tas;
using System;
using System.Collections.Generic;

namespace SAM.Analytical.Tas.TPD
{
    public static partial class Modify
    {
        /// <summary>
        /// Reports one system component the export to TAS Systems left out, once per component. Connections,
        /// controllers and room units are not plant or air components of their own and are ignored here.
        /// </summary>
        /// <param name="diagnostics">Collection to add to; null means nobody asked.</param>
        /// <param name="systemComponent">The component with no TAS counterpart.</param>
        /// <param name="guids_Skipped">Guids already reported; the component's guid is added.</param>
        public static bool AddSkippedComponent(this Core.Diagnostics diagnostics, Core.Systems.ISystemComponent systemComponent, HashSet<Guid> guids_Skipped)
        {
            if (systemComponent == null || systemComponent is ISystemConnection || systemComponent is ISystemController || systemComponent is ISystemSpaceComponent)
            {
                return false;
            }

            if (!(systemComponent is SAMObject sAMObject) || guids_Skipped == null || !guids_Skipped.Add(sAMObject.Guid) || diagnostics == null)
            {
                return false;
            }

            string typeName = systemComponent.GetType().Name;

            return diagnostics.Add(
                DiagnosticSeverity.Warning,
                DiagnosticDetail.Summary,
                Subject(systemComponent),
                () => string.Format("{0} was not exported to TAS Systems{1}.", typeName, typeName.StartsWith("Display", StringComparison.Ordinal) ? string.Empty : ", because it has no display geometry"),
                TasDiagnosticCodes.TPDComponentSkipped);
        }

        /// <summary>
        /// Reports every air or liquid connection of the plant room that should have become a duct or a pipe and did
        /// not: both ends were exported and TAS refused the link, or an end was left out.
        /// </summary>
        /// <remarks>
        /// A member of a replicated air system group is neither exported nor skipped - TAS copies it from the first
        /// member - so an air connection ending on one is not a loss. A liquid system is never replicated, so there
        /// any end that has no plant component of its own is.
        /// </remarks>
        /// <param name="diagnostics">Collection to add to; null means nobody asked.</param>
        /// <param name="systemPlantRoom">The plant room that was exported.</param>
        /// <param name="systemType">Air or liquid.</param>
        /// <param name="guids_Exported">Components of that kind that have a TAS counterpart.</param>
        /// <param name="guids_Skipped">Components reported by <see cref="AddSkippedComponent"/>.</param>
        /// <param name="guids_Connected">Connections that became a duct or a pipe.</param>
        /// <returns>The number of connections lost.</returns>
        public static int AddSkippedConnections(this Core.Diagnostics diagnostics, SystemPlantRoom systemPlantRoom, SystemType systemType, HashSet<Guid> guids_Exported, HashSet<Guid> guids_Skipped, HashSet<Guid> guids_Connected)
        {
            int result = 0;

            List<ISystemConnection> systemConnections = systemPlantRoom?.GetSystemConnections();
            if (systemConnections == null || systemType == null)
            {
                return result;
            }

            bool liquid = systemType == new SystemType(typeof(LiquidSystem));

            foreach (ISystemConnection systemConnection in systemConnections)
            {
                if (systemConnection == null || systemConnection.SystemType != systemType || guids_Connected.Contains(systemConnection.Guid))
                {
                    continue;
                }

                List<Core.Systems.SystemComponent> systemComponents = systemPlantRoom.GetRelatedObjects<Core.Systems.SystemComponent>(systemConnection);
                systemComponents?.RemoveAll(x => x is ISystemConnection || x is ISystemController);
                if (systemComponents == null || systemComponents.Count < 2)
                {
                    continue;
                }

                bool exported = systemComponents.TrueForAll(x => guids_Exported.Contains(x.Guid));
                bool skipped = systemComponents.Exists(x => guids_Skipped.Contains(x.Guid));
                if (!exported && !skipped && !liquid)
                {
                    continue;
                }

                result++;

                string from = Subject(systemComponents[0]);
                string to = Subject(systemComponents[1]);

                diagnostics?.Add(
                    DiagnosticSeverity.Warning,
                    DiagnosticDetail.Summary,
                    string.Format("{0} to {1}", from, to),
                    () => string.Format("The {0} connection was not exported to TAS Systems{1}.", liquid ? "liquid" : "air", exported ? ", because TAS did not accept it" : ", because TAS Systems has no matching component at one end"),
                    TasDiagnosticCodes.TPDConnectionSkipped);
            }

            return result;
        }

        /// <summary>
        /// Reads the text TAS returned from a document simulation and reports it.
        /// </summary>
        /// <param name="diagnostics">Collection to add to; null means nobody asked.</param>
        /// <param name="returned">What <c>TPDDoc.Simulate</c> returned.</param>
        /// <param name="path_TPD">The simulated document, for the record.</param>
        /// <returns>False only for a measured failure answer. See <see cref="SimulationDiagnostic"/>.</returns>
        public static bool AddSimulationAnswer(this Core.Diagnostics diagnostics, string returned, string path_TPD)
        {
            switch (SimulationDiagnostic.Classify(returned))
            {
                case SimulationDiagnosticKind.KnownSuccess:
                    return true;

                case SimulationDiagnosticKind.KnownFailure:
                    diagnostics?.Add(DiagnosticSeverity.Error, DiagnosticDetail.Summary, path_TPD, () => string.Format("TAS Systems did not simulate. It answered: \"{0}\".", returned.Trim()), TasDiagnosticCodes.TPDSimulationFailed);
                    return false;

                case SimulationDiagnosticKind.Silent:
                    diagnostics?.Add(DiagnosticSeverity.Warning, DiagnosticDetail.Summary, path_TPD, () => "TAS Systems returned no answer from the simulation; check the results before using them.", TasDiagnosticCodes.SimulationNotEvidenced);
                    return true;

                default:
                    diagnostics?.Add(DiagnosticSeverity.Warning, DiagnosticDetail.Summary, path_TPD, () => string.Format("TAS Systems returned an unknown answer: \"{0}\". Check the results before using them.", returned.Trim()), TasDiagnosticCodes.SimulationUnrecognisedAnswer);
                    return true;
            }
        }

        /// <summary>
        /// Reports a coil or fan with no energy group in TAS: it conditions or moves the air, but TAS Systems reports
        /// no energy for it. Decided from the SAM link and the groups exported, which is exactly what the export uses.
        /// </summary>
        /// <param name="diagnostics">Collection to add to; null means nobody asked.</param>
        /// <param name="systemPlantRoom">The plant room being exported.</param>
        /// <param name="systemComponent">The exported air component.</param>
        /// <param name="guids_Exported">Plant components, groups included, that have a TAS counterpart.</param>
        public static bool AddMissingEnergyGroup(this Core.Diagnostics diagnostics, SystemPlantRoom systemPlantRoom, Core.Systems.SystemComponent systemComponent, HashSet<Guid> guids_Exported)
        {
            if (diagnostics == null || systemPlantRoom == null || systemComponent == null)
            {
                return false;
            }

            string group;
            CollectionLink collectionLink;
            bool found;
            switch (systemComponent)
            {
                case SystemHeatingCoil systemHeatingCoil:
                    group = "a heating";
                    collectionLink = systemHeatingCoil.GetValue<CollectionLink>(SystemHeatingColiParameter.HeatingCollection);
                    found = Exported(systemPlantRoom.GetSystemComponents<HeatingSystemCollection>(), collectionLink, guids_Exported);
                    break;

                case SystemCoolingCoil systemCoolingCoil:
                    group = "a cooling";
                    collectionLink = systemCoolingCoil.GetValue<CollectionLink>(SystemCoolingCoilParameter.CoolingCollection);
                    found = Exported(systemPlantRoom.GetSystemComponents<CoolingSystemCollection>(), collectionLink, guids_Exported);
                    break;

                case SystemFan systemFan:
                    group = "an electrical";
                    collectionLink = systemFan.GetValue<CollectionLink>(AirSystemComponentParameter.ElectricalCollection);
                    found = Exported(systemPlantRoom.GetSystemComponents<ElectricalSystemCollection>(), collectionLink, guids_Exported);
                    break;

                default:
                    return false;
            }

            if (found)
            {
                return false;
            }

            return diagnostics.Add(
                DiagnosticSeverity.Warning,
                DiagnosticDetail.Summary,
                Subject(systemComponent),
                () => collectionLink == null
                    ? string.Format("Not linked to {0} group, so TAS Systems reports no energy use for it.", group)
                    : string.Format("Linked to {0} group '{1}' that was not exported, so TAS Systems reports no energy use for it.", group, collectionLink.Name),
                TasDiagnosticCodes.TPDEnergyGroupMissing);
        }

        private static bool Exported<T>(List<T> collections, CollectionLink collectionLink, HashSet<Guid> guids_Exported) where T : SAMObject
        {
            return collectionLink != null && collections != null && collections.Exists(x => x.Name == collectionLink.Name && guids_Exported != null && guids_Exported.Contains(x.Guid));
        }

        /// <summary>
        /// Reports a room TAS holds no zone load for: nothing in the building simulation matched its space name.
        /// </summary>
        internal static void AddMissingZoneLoad(this Core.Diagnostics diagnostics, Core.Systems.SystemComponent systemComponent, global::TPD.ISystemComponent systemComponent_TPD)
        {
            if (diagnostics != null && systemComponent is SystemSpace && systemComponent_TPD != null && (int)((dynamic)systemComponent_TPD).GetZoneLoadCount() == 0)
            {
                diagnostics.Add(DiagnosticSeverity.Warning, DiagnosticDetail.Summary, Subject(systemComponent), () => "No zone of the building simulation (TSD) matches the room, so TAS Systems has no load for it.", TasDiagnosticCodes.TPDZoneLoadMissing);
            }
        }

        private static string Subject(Core.Systems.ISystemComponent systemComponent)
        {
            string name = (systemComponent as SAMObject)?.Name;
            return string.IsNullOrWhiteSpace(name) ? systemComponent?.GetType().Name : string.Format("'{0}'", name);
        }
    }
}
