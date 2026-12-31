Imports System.Configuration
Imports System.IO
Imports Common
Imports NextPlayer
Imports Serilog
Imports Serilog.Events
Imports Serilog.Sinks.InMemory


<TestClass>
Public Class UserConfigUpgradeTest

    Private Const SectionName = "EnvironmentSection"


    Private mRoot As String


    Private mSink As InMemorySink


    <TestInitialize>
    Public Sub Initialize()
        mRoot = Path.Combine(Path.GetTempPath(), $"next-player-upgrade-{Guid.NewGuid():N}")
        mSink = New InMemorySink()
        InterfaceMapper.SetInstance(Of ILogger)(New LoggerConfiguration().WriteTo.Sink(mSink).CreateLogger())
    End Sub


    <TestCleanup>
    Public Sub Cleanup()
        If Directory.Exists(mRoot) Then Directory.Delete(mRoot, True)
    End Sub


    Private ReadOnly Property CurrentPath As String
        Get
            Return ConfigPath("3.0.0.0")
        End Get
    End Property


    <TestMethod>
    <TestCategory("Configuration")>
    Public Sub CarrySection_OlderVersion_Copied()
        WriteUserConfig("2.1.2.0", EnvironmentSection("Hall", "Stage"))
        WriteUserConfig("3.0.0.0", "")

        Dim carried = Carry()

        Assert.IsTrue(carried)
        Dim envs = LoadEnvironments()
        CollectionAssert.AreEqual({"Hall", "Stage"}, envs.Select(Function(e) e.Name).ToArray())
        Assert.IsFalse(envs(0).IsEditEnabled)
        Assert.IsTrue(envs(0).IsPositionChangeEnabled)
        Assert.IsTrue(File.ReadAllText(CurrentPath).Contains("Kept-3.0.0.0.tpl"))
        Assert.AreEqual(0, WarningCount())
    End Sub


    <TestMethod>
    <TestCategory("Configuration")>
    Public Sub CarrySection_CurrentMissing_Created()
        WriteUserConfig("2.1.2.0", EnvironmentSection("Hall"))

        Dim carried = Carry()

        Assert.IsTrue(carried)
        Assert.IsTrue(File.Exists(CurrentPath))
        CollectionAssert.AreEqual({"Hall"}, LoadEnvironments().Select(Function(e) e.Name).ToArray())
    End Sub


    <TestMethod>
    <TestCategory("Configuration")>
    Public Sub CarrySection_SeveralOlderVersions_NewestCopied()
        WriteUserConfig("1.9.0.0", EnvironmentSection("Oldest"))
        WriteUserConfig("2.9.0.0", EnvironmentSection("Older"))
        WriteUserConfig("2.10.0.0", EnvironmentSection("Newest"))
        WriteUserConfig("3.1.0.0", EnvironmentSection("Future"))
        WriteUserConfig("backup", EnvironmentSection("Backup"))
        WriteUserConfig("3.0.0.0", "")

        Dim carried = Carry()

        Assert.IsTrue(carried)
        CollectionAssert.AreEqual({"Newest"}, LoadEnvironments().Select(Function(e) e.Name).ToArray())
    End Sub


    <TestMethod>
    <TestCategory("Configuration")>
    Public Sub CarrySection_NoOlderVersion_DefaultsAndWarning()
        WriteUserConfig("3.0.0.0", "")
        WriteUserConfig("3.1.0.0", EnvironmentSection("Future"))
        Dim before = File.ReadAllBytes(CurrentPath)

        Dim carried = Carry()

        Assert.IsFalse(carried)
        CollectionAssert.AreEqual(before, File.ReadAllBytes(CurrentPath))
        Assert.AreEqual(1, WarningCount())
    End Sub


    <TestMethod>
    <TestCategory("Configuration")>
    Public Sub CarrySection_CorruptOlderFile_DefaultsAndWarning()
        Directory.CreateDirectory(Path.GetDirectoryName(ConfigPath("2.1.2.0")))
        File.WriteAllText(ConfigPath("2.1.2.0"), "<configuration><EnvironmentSection><Environments>")
        WriteUserConfig("3.0.0.0", "")
        Dim before = File.ReadAllBytes(CurrentPath)

        Dim carried = Carry()

        Assert.IsFalse(carried)
        CollectionAssert.AreEqual(before, File.ReadAllBytes(CurrentPath))
        Assert.AreEqual(1, WarningCount())
        Assert.IsNotNull(mSink.LogEvents.Single(Function(e) e.Level = LogEventLevel.Warning).Exception)
    End Sub


    <TestMethod>
    <TestCategory("Configuration")>
    Public Sub CarrySection_UnknownAttribute_DefaultsAndWarning()
        WriteUserConfig("2.1.2.0", "<EnvironmentSection><Environments><clear /><Environment Name=""Hall"" Unknown=""1"" /></Environments></EnvironmentSection>")
        WriteUserConfig("3.0.0.0", "")
        Dim before = File.ReadAllBytes(CurrentPath)

        Dim carried = Carry()

        Assert.IsFalse(carried)
        CollectionAssert.AreEqual(before, File.ReadAllBytes(CurrentPath))
        Assert.AreEqual(1, WarningCount())
    End Sub


    <TestMethod>
    <TestCategory("Configuration")>
    Public Sub CarrySection_OlderWithoutSection_DefaultsAndWarning()
        WriteUserConfig("2.1.2.0", "")
        WriteUserConfig("3.0.0.0", "")
        Dim before = File.ReadAllBytes(CurrentPath)

        Dim carried = Carry()

        Assert.IsFalse(carried)
        CollectionAssert.AreEqual(before, File.ReadAllBytes(CurrentPath))
        Assert.AreEqual(1, WarningCount())
    End Sub


    <TestMethod>
    <TestCategory("Configuration")>
    Public Sub CarrySection_SectionPresent_NotOverwritten()
        WriteUserConfig("2.1.2.0", EnvironmentSection("Old"))
        WriteUserConfig("3.0.0.0", EnvironmentSection("Current"))
        Dim before = File.ReadAllBytes(CurrentPath)

        Dim carried = Carry()

        Assert.IsFalse(carried)
        CollectionAssert.AreEqual(before, File.ReadAllBytes(CurrentPath))
        CollectionAssert.AreEqual({"Current"}, LoadEnvironments().Select(Function(e) e.Name).ToArray())
        Assert.AreEqual(0, WarningCount())
    End Sub


    <TestMethod>
    <TestCategory("Configuration")>
    Public Sub FindPreviousConfigFile_NewestOlderFolderEmpty_Nothing()
        WriteUserConfig("2.0.0.0", EnvironmentSection("Hall"))
        Directory.CreateDirectory(Path.GetDirectoryName(ConfigPath("2.1.2.0")))
        WriteUserConfig("3.0.0.0", "")

        Dim found = UserConfigUpgrade.FindPreviousConfigFile(CurrentPath)

        Assert.IsNull(found)
    End Sub


    <TestMethod>
    <TestCategory("Configuration")>
    Public Sub FindPreviousConfigFile_OlderVersion_Found()
        WriteUserConfig("2.1.2.0", EnvironmentSection("Hall"))
        WriteUserConfig("3.0.0.0", "")

        Dim found = UserConfigUpgrade.FindPreviousConfigFile(CurrentPath)

        Assert.AreEqual(ConfigPath("2.1.2.0"), found)
    End Sub


    Private Function ConfigPath(version As String) As String
        Return Path.Combine(mRoot, "NextPlayer.exe_Url_test", version, "user.config")
    End Function


    Private Sub WriteUserConfig(version As String, section As String)
        Dim filePath = ConfigPath(version)
        Directory.CreateDirectory(Path.GetDirectoryName(filePath))
        File.WriteAllText(filePath,
            "<?xml version=""1.0"" encoding=""utf-8""?>" & vbCrLf &
            "<configuration>" & vbCrLf &
            section & vbCrLf &
            "<userSettings><NextPlayer.MySettings>" &
            $"<setting name=""LastPlaylistFile"" serializeAs=""String""><value>Kept-{version}.tpl</value></setting>" &
            "</NextPlayer.MySettings></userSettings>" & vbCrLf &
            "</configuration>" & vbCrLf)
    End Sub


    Private Function EnvironmentSection(ParamArray names As String()) As String
        Dim text = "<EnvironmentSection><Environments><clear />"

        For Each name In names
            text &= $"<Environment Name=""{name}"" IsEditEnabled=""false"" IsPositionChangeEnabled=""true"" MainWindowSplit=""333"" StatusWindowSplit=""144""><PlayerWindowPosition Left=""10"" Top=""20"" Width=""820"" Height=""760"" /></Environment>"
        Next

        Return text & "</Environments></EnvironmentSection>"
    End Function


    Private Function Carry() As Boolean
        Return UserConfigUpgrade.CarrySection(CurrentPath, SectionName, AddressOf EnvironmentConfigurationSection.Validate)
    End Function


    Private Function WarningCount() As Integer
        Return mSink.LogEvents.Count(Function(e) e.Level = LogEventLevel.Warning)
    End Function


    Private Function LoadEnvironments() As List(Of EnvironmentConfigurationElement)
        Dim exePath = Path.Combine(mRoot, "NextPlayer.exe.config")
        File.WriteAllText(exePath,
            "<?xml version=""1.0"" encoding=""utf-8""?>" & vbCrLf &
            "<configuration>" & vbCrLf &
            "  <configSections>" & vbCrLf &
            $"    <section name=""{SectionName}"" type=""NextPlayer.EnvironmentConfigurationSection, NextPlayer"" allowExeDefinition=""MachineToLocalUser"" requirePermission=""false"" />" & vbCrLf &
            "    <sectionGroup name=""userSettings"" type=""System.Configuration.UserSettingsGroup, System, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089"">" & vbCrLf &
            "      <section name=""NextPlayer.MySettings"" type=""System.Configuration.ClientSettingsSection, System, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089"" allowExeDefinition=""MachineToLocalUser"" requirePermission=""false"" />" & vbCrLf &
            "    </sectionGroup>" & vbCrLf &
            "  </configSections>" & vbCrLf &
            "</configuration>" & vbCrLf)
        Dim roamingPath = Path.Combine(mRoot, "roaming.config")
        File.WriteAllText(roamingPath, "<configuration />")
        Dim map As New ExeConfigurationFileMap With {
            .ExeConfigFilename = exePath,
            .RoamingUserConfigFilename = roamingPath,
            .LocalUserConfigFilename = CurrentPath}
        Dim config = System.Configuration.ConfigurationManager.OpenMappedExeConfiguration(map, ConfigurationUserLevel.PerUserRoamingAndLocal)
        Dim section = CType(config.GetSection(SectionName), EnvironmentConfigurationSection)
        Return section.Environments.Cast(Of EnvironmentConfigurationElement)().ToList()
    End Function

End Class
