// SPDX-License-Identifier: LGPL-3.0-or-later
// Copyright (c) 2020-2026 Michal Dengusiak & Jakub Ziolkowski and contributors

using NUnit.Framework;
using SAM.Analytical.Systems;
using SAM.Core;
using SAM.Core.Systems;
using SAM.Core.Tas;
using System;
using System.Collections.Generic;
using System.Linq;
using TpdModify = SAM.Analytical.Tas.TPD.Modify;

namespace SAM.Analytical.Tas.TM59.Tests
{
    /// <summary>
    /// The report of what <c>Convert.ToTPD</c> left out. The decisions are made on SAM objects and on TAS's answer
    /// text, so they run here without TAS; the calls from the export itself are covered by the licensed runs in
    /// <c>Documentation/Mollier-TasExport-Q4-PR.md</c>.
    /// </summary>
    [TestFixture]
    public class TPDConversionDiagnosticsTests
    {
        private static readonly Core.Systems.SystemType liquid = new Core.Systems.SystemType(typeof(LiquidSystem));
        private static readonly Core.Systems.SystemType air = new Core.Systems.SystemType(typeof(AirSystem));

        private static HashSet<Guid> Guids(params SAMObject[] sAMObjects)
        {
            return new HashSet<Guid>(sAMObjects.Select(x => x.Guid));
        }

        [Test]
        public void SkippedComponent_IsOneWarning_HoweverOftenItIsMet()
        {
            Diagnostics diagnostics = new Diagnostics();
            HashSet<Guid> guids_Skipped = new HashSet<Guid>();
            SystemBoiler systemBoiler = new SystemBoiler("Boiler");

            Assert.That(diagnostics.AddSkipped(systemBoiler, guids_Skipped), Is.True);
            Assert.That(diagnostics.AddSkipped(systemBoiler, guids_Skipped), Is.False);

            Diagnostic diagnostic = diagnostics.Single();
            Assert.That(diagnostic.Severity, Is.EqualTo(DiagnosticSeverity.Warning));
            Assert.That(diagnostic.Code, Is.EqualTo(TasDiagnosticCodes.TPDComponentSkipped));
            Assert.That(diagnostic.Subject, Is.EqualTo("'Boiler'"));
            Assert.That(diagnostic.Message, Does.Contain("no display geometry"));
        }

        [Test]
        public void SkippedComponent_WithoutACollection_IsStillRemembered()
        {
            HashSet<Guid> guids_Skipped = new HashSet<Guid>();
            SystemBoiler systemBoiler = new SystemBoiler("Boiler");

            Assert.That(((Diagnostics)null).AddSkipped(systemBoiler, guids_Skipped), Is.False);
            Assert.That(guids_Skipped, Does.Contain(systemBoiler.Guid));
        }

        /// <summary>The first break of the Mollier export: a coil piped straight to a boiler, which TAS Systems cannot hold.</summary>
        [Test]
        public void LiquidConnection_WithACoilAtOneEnd_IsReported()
        {
            SystemPlantRoom systemPlantRoom = new SystemPlantRoom("Plant Room");
            LiquidSystem liquidSystem = new LiquidSystem("Heating Hot Water");
            SystemBoiler systemBoiler = new SystemBoiler("Boiler");
            SystemHeatingCoil systemHeatingCoil = new SystemHeatingCoil("Heating Coil");
            systemPlantRoom.Add(liquidSystem);
            Assert.That(systemPlantRoom.Connect(systemBoiler, systemHeatingCoil, out _, liquidSystem, 1, 3), Is.True);

            Diagnostics diagnostics = new Diagnostics();
            int count = TpdModify.AddSkippedConnections(diagnostics, systemPlantRoom, liquid, Guids(systemBoiler), Guids(), Guids());

            Assert.That(count, Is.EqualTo(1));
            Assert.That(diagnostics.Single().Code, Is.EqualTo(TasDiagnosticCodes.TPDConnectionSkipped));
            Assert.That(diagnostics.Single().Severity, Is.EqualTo(DiagnosticSeverity.Warning));
            Assert.That(TpdModify.AddSkippedConnections(diagnostics, systemPlantRoom, air, Guids(systemBoiler), Guids(), Guids()), Is.Zero, "a liquid connection is not an air one");
        }

        [Test]
        public void AirConnection_IsLost_OnlyWhenNothingReplacesIt()
        {
            SystemPlantRoom systemPlantRoom = new SystemPlantRoom("Plant Room");
            AirSystem airSystem = new AirSystem("Air System");
            SystemFan systemFan = new SystemFan("Fan");
            SystemDamper systemDamper = new SystemDamper("Damper");
            systemPlantRoom.Add(airSystem);
            Assert.That(systemPlantRoom.Connect(systemFan, systemDamper, out ISystemConnection systemConnection, airSystem, 1, 0), Is.True);

            int Count(HashSet<Guid> exported, HashSet<Guid> skipped, HashSet<Guid> connected) => TpdModify.AddSkippedConnections(new Diagnostics(), systemPlantRoom, air, exported, skipped, connected);

            Assert.Multiple(() =>
            {
                Assert.That(Count(Guids(systemFan, systemDamper), Guids(), new HashSet<Guid> { systemConnection.Guid }), Is.Zero, "became a duct");
                Assert.That(Count(Guids(systemFan, systemDamper), Guids(), Guids()), Is.EqualTo(1), "both ends exported, TAS made no duct");
                Assert.That(Count(Guids(systemFan), Guids(systemDamper), Guids()), Is.EqualTo(1), "one end was left out");
                Assert.That(Count(Guids(systemFan), Guids(), Guids()), Is.Zero, "the other end is a replicated group member, copied by TAS");
            });
        }

        [Test]
        public void EnergyGroup_IsMissing_UnlessTheLinkedGroupWasExported()
        {
            SystemPlantRoom systemPlantRoom = new SystemPlantRoom("Plant Room");
            HeatingSystemCollection heatingSystemCollection = new HeatingSystemCollection("Heating Circuit Group");
            systemPlantRoom.Add(heatingSystemCollection);

            SystemHeatingCoil unlinked = new SystemHeatingCoil("Unlinked");
            SystemHeatingCoil linked = new SystemHeatingCoil("Linked");
            linked.SetValue(SystemHeatingColiParameter.HeatingCollection, new CollectionLink(CollectionType.Heating, heatingSystemCollection.Name));

            Diagnostics diagnostics = new Diagnostics();
            Assert.Multiple(() =>
            {
                Assert.That(TpdModify.AddMissingEnergyGroup(diagnostics, systemPlantRoom, linked, Guids(heatingSystemCollection)), Is.False);
                Assert.That(TpdModify.AddMissingEnergyGroup(diagnostics, systemPlantRoom, linked, Guids()), Is.True);
                Assert.That(TpdModify.AddMissingEnergyGroup(diagnostics, systemPlantRoom, unlinked, Guids(heatingSystemCollection)), Is.True);
                Assert.That(TpdModify.AddMissingEnergyGroup(diagnostics, systemPlantRoom, new SystemCoolingCoil("Cooling Coil"), Guids()), Is.True);
                Assert.That(TpdModify.AddMissingEnergyGroup(diagnostics, systemPlantRoom, new SystemFan("Fan"), Guids()), Is.True);
                Assert.That(TpdModify.AddMissingEnergyGroup(diagnostics, systemPlantRoom, new SystemDamper("Damper"), Guids()), Is.False);
            });

            Assert.That(diagnostics.Select(x => x.Code), Is.All.EqualTo(TasDiagnosticCodes.TPDEnergyGroupMissing));
            Assert.That(diagnostics.Select(x => x.Severity), Is.All.EqualTo(DiagnosticSeverity.Warning));
            Assert.That(diagnostics.Count, Is.EqualTo(4));
        }

        [TestCase("Done", true, null, DiagnosticSeverity.Info)]
        [TestCase("Plant room has no components", false, TasDiagnosticCodes.TPDSimulationFailed, DiagnosticSeverity.Error)]
        [TestCase("Sizing Flow Failed", false, TasDiagnosticCodes.TPDSimulationFailed, DiagnosticSeverity.Error)]
        [TestCase("Main PlantRoom Has Errors", false, TasDiagnosticCodes.TPDSimulationFailed, DiagnosticSeverity.Error)]
        [TestCase("Something new", true, TasDiagnosticCodes.SimulationUnrecognisedAnswer, DiagnosticSeverity.Warning)]
        [TestCase("", true, TasDiagnosticCodes.SimulationNotEvidenced, DiagnosticSeverity.Warning)]
        [TestCase(null, true, TasDiagnosticCodes.SimulationNotEvidenced, DiagnosticSeverity.Warning)]
        public void SimulationAnswer_IsReportedVerbatim_AndOnlyAMeasuredFailureFails(string returned, bool expected, string code, DiagnosticSeverity severity)
        {
            Diagnostics diagnostics = new Diagnostics();

            Assert.That(TpdModify.AddSimulationAnswer(diagnostics, returned, "model.tpd"), Is.EqualTo(expected));
            Assert.That(TpdModify.AddSimulationAnswer(null, returned, "model.tpd"), Is.EqualTo(expected), "the answer does not depend on anyone asking for a report");

            if (code == null)
            {
                Assert.That(diagnostics, Is.Empty);
                return;
            }

            Diagnostic diagnostic = diagnostics.Single();
            Assert.That(diagnostic.Code, Is.EqualTo(code));
            Assert.That(diagnostic.Severity, Is.EqualTo(severity));
            Assert.That(diagnostic.Subject, Is.EqualTo("model.tpd"));
            if (!string.IsNullOrEmpty(returned))
            {
                Assert.That(diagnostic.Message, Does.Contain(returned));
            }
        }

        [Test]
        public void Codes_AreTheReleasedOnes()
        {
            Assert.That(
                new[] { TasDiagnosticCodes.TPDComponentSkipped, TasDiagnosticCodes.TPDConnectionSkipped, TasDiagnosticCodes.TPDEnergyGroupMissing, TasDiagnosticCodes.TPDZoneLoadMissing, TasDiagnosticCodes.TPDSimulationFailed },
                Is.EqualTo(new[] { "TAS-TPD-001", "TAS-TPD-002", "TAS-TPD-003", "TAS-TPD-004", "TAS-TPD-005" }));
        }
    }

    internal static class TPDConversionDiagnosticsTestExtensions
    {
        public static bool AddSkipped(this Diagnostics diagnostics, Core.Systems.ISystemComponent systemComponent, HashSet<Guid> guids_Skipped)
        {
            return TpdModify.AddSkippedComponent(diagnostics, systemComponent, guids_Skipped);
        }
    }
}
