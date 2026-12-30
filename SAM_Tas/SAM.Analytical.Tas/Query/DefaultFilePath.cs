// SPDX-License-Identifier: LGPL-3.0-or-later
// Copyright (c) 2020–2026 Michal Dengusiak & Jakub Ziolkowski and contributors

namespace SAM.Analytical.Tas
{
    public static partial class Query
    {
        /// <summary>
        /// The path of a default Tas file, for example "Calendars.tcr". Each file is looked up on its own: the user's
        /// copy in Documents\SAM wins, otherwise the installed one is used, whatever else the user's folder holds.
        /// </summary>
        public static string DefaultPath(this TasSettingParameter tasSettingParameter)
        {
            if(!ActiveSetting.Setting.TryGetValue(tasSettingParameter, out string name) || string.IsNullOrWhiteSpace(name))
            {
                return null;
            }

            return Core.Query.ResourcesPath(typeof(Query).Assembly, name);
        }
    }
}
