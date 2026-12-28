Imports System.Configuration
Imports System.IO
Imports NextPlayer


<TestClass>
Public Class EnvironmentConfigurationTest

    Private Const SectionName = "EnvironmentSection"


    Private mFile As String


    <TestInitialize>
    Public Sub Initialize()
        mFile = Path.Combine(Path.GetTempPath(), $"next-player-env-{Guid.NewGuid():N}.config")
    End Sub


    <TestCleanup>
    Public Sub Cleanup()
        If File.Exists(mFile) Then File.Delete(mFile)
    End Sub


    <TestMethod>
    <TestCategory("Configuration")>
    Public Sub EnvironmentSection_UseNAudioFalse_Loads()
        WriteConfig("<Environment Name=""Hall"" IsEditEnabled=""false"" UseNAudio=""false"" MainWindowSplit=""310"" StatusWindowSplit=""150"" />")

        Dim envs = LoadEnvironments()

        CollectionAssert.AreEqual({"Hall"}, envs.Select(Function(e) e.Name).ToArray())
        Assert.IsFalse(envs(0).IsEditEnabled)
    End Sub


    <TestMethod>
    <TestCategory("Configuration")>
    Public Sub EnvironmentSection_UseNAudioTrue_Loads()
        WriteConfig("<Environment Name=""Hall"" IsEditEnabled=""false"" UseNAudio=""true"" MainWindowSplit=""310"" StatusWindowSplit=""150"" />")

        Dim envs = LoadEnvironments()

        CollectionAssert.AreEqual({"Hall"}, envs.Select(Function(e) e.Name).ToArray())
        Assert.IsFalse(envs(0).IsEditEnabled)
    End Sub


    <TestMethod>
    <TestCategory("Configuration")>
    Public Sub EnvironmentSection_WithoutUseNAudio_Loads()
        WriteConfig("<Environment Name=""Hall"" IsEditEnabled=""false"" MainWindowSplit=""310"" StatusWindowSplit=""150"" />")

        Dim envs = LoadEnvironments()

        CollectionAssert.AreEqual({"Hall"}, envs.Select(Function(e) e.Name).ToArray())
        Assert.IsFalse(envs(0).IsEditEnabled)
    End Sub


    <TestMethod>
    <TestCategory("Configuration")>
    Public Sub EnvironmentSection_Saved_UseNAudioNotWritten()
        WriteConfig("<Environment Name=""Hall"" UseNAudio=""false"" />")
        Dim config = OpenConfig()
        Dim section = CType(config.GetSection(SectionName), EnvironmentConfigurationSection)
        section.Environments.Clear()
        section.Environments.Add(New EnvironmentConfigurationElement With {.Name = "Stage", .IsEditEnabled = False})

        config.Save(ConfigurationSaveMode.Modified)

        Assert.IsFalse(File.ReadAllText(mFile).Contains("UseNAudio"))
        CollectionAssert.AreEqual({"Stage"}, LoadEnvironments().Select(Function(e) e.Name).ToArray())
    End Sub


    Private Sub WriteConfig(environment As String)
        File.WriteAllText(mFile,
            "<?xml version=""1.0"" encoding=""utf-8""?>" & vbCrLf &
            "<configuration>" & vbCrLf &
            "  <configSections>" & vbCrLf &
            $"    <section name=""{SectionName}"" type=""NextPlayer.EnvironmentConfigurationSection, NextPlayer"" allowExeDefinition=""MachineToLocalUser"" requirePermission=""false"" />" & vbCrLf &
            "  </configSections>" & vbCrLf &
            $"  <{SectionName}>" & vbCrLf &
            "    <Environments>" & vbCrLf &
            "      <clear />" & vbCrLf &
            $"      {environment}" & vbCrLf &
            "    </Environments>" & vbCrLf &
            $"  </{SectionName}>" & vbCrLf &
            "</configuration>" & vbCrLf)
    End Sub


    Private Function OpenConfig() As Configuration
        Dim map As New ExeConfigurationFileMap With {.ExeConfigFilename = mFile}
        Return System.Configuration.ConfigurationManager.OpenMappedExeConfiguration(map, ConfigurationUserLevel.None)
    End Function


    Private Function LoadEnvironments() As List(Of EnvironmentConfigurationElement)
        Dim section = CType(OpenConfig().GetSection(SectionName), EnvironmentConfigurationSection)
        Return section.Environments.Cast(Of EnvironmentConfigurationElement)().ToList()
    End Function

End Class
