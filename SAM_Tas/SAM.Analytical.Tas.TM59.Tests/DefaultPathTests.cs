// SPDX-License-Identifier: LGPL-3.0-or-later
// Copyright (c) 2020–2026 Michal Dengusiak & Jakub Ziolkowski and contributors

using NUnit.Framework;
using SAM.Analytical.Tas;
using SAM.Core;
using System;
using System.IO;

namespace SAM.Analytical.Tas.TM59.Tests
{
    /// <summary>
    /// Default Tas files are found one by one. An earlier resources folder that holds other files but not the
    /// requested one must not hide the copy in a later folder. Documents\SAM and %APPDATA%\SAM are not touched: the
    /// two folders used are the parent of the test output folder and the test output folder, in that search order.
    /// </summary>
    [TestFixture]
    [NonParallelizable]
    public class DefaultPathTests
    {
        private string name;
        private string originalName;
        private string earlierDirectory;
        private string laterDirectory;
        private string strayPath;

        [SetUp]
        public void SetUp()
        {
            string assemblyDirectory = SAM.Core.Query.ExecutingAssemblyDirectory();

            name = "DefaultPathTests_" + Guid.NewGuid().ToString("N") + ".tcr";
            earlierDirectory = Path.Combine(Path.GetDirectoryName(assemblyDirectory), "resources", "Analytical", "Tas");
            laterDirectory = Path.Combine(assemblyDirectory, "resources", "Analytical", "Tas");

            Directory.CreateDirectory(earlierDirectory);
            Directory.CreateDirectory(laterDirectory);

            strayPath = Path.Combine(earlierDirectory, "Stray_" + name);
            File.WriteAllText(strayPath, "stray");

            Assert.That(ActiveSetting.Setting.TryGetValue(TasSettingParameter.DefaultTCRFileName, out originalName), Is.True);
            ActiveSetting.Setting.SetValue(TasSettingParameter.DefaultTCRFileName, name);
        }

        [TearDown]
        public void TearDown()
        {
            ActiveSetting.Setting.SetValue(TasSettingParameter.DefaultTCRFileName, originalName);

            File.Delete(strayPath);
            File.Delete(Path.Combine(earlierDirectory, name));
            File.Delete(Path.Combine(laterDirectory, name));
        }

        [Test]
        public void DefaultPath_EarlierFolderHoldsOnlyOtherFiles_ReturnsTheFileThatExists()
        {
            string expected = Path.Combine(laterDirectory, name);
            File.WriteAllText(expected, "installed");

            Assert.That(TasSettingParameter.DefaultTCRFileName.DefaultPath(), Is.EqualTo(expected).IgnoreCase);
        }

        [Test]
        public void DefaultPath_FileInBothFolders_ReturnsTheEarlierOne()
        {
            string expected = Path.Combine(earlierDirectory, name);
            File.WriteAllText(expected, "user");
            File.WriteAllText(Path.Combine(laterDirectory, name), "installed");

            Assert.That(TasSettingParameter.DefaultTCRFileName.DefaultPath(), Is.EqualTo(expected).IgnoreCase);
        }
    }
}
