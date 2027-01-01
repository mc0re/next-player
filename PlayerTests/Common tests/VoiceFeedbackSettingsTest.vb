Imports System.Configuration
Imports System.Reflection
Imports NextPlayer


<TestClass>
<TestCategory("Voice feedback settings")>
Public Class VoiceFeedbackSettingsTest

#Region " Test utility "

    ''' <summary>
    ''' The user setting of the application (<c>MySettings</c> is Friend); Nothing when there is none.
    ''' </summary>
    Private Shared Function GetSettingProperty(name As String) As PropertyInfo
        Return GetType(AppConfiguration).Assembly.GetType("NextPlayer.MySettings").GetProperty(name)
    End Function


    Private Shared Function CreateEnvironments() As List(Of EnvironmentConfigurationElement)
        Return New List(Of EnvironmentConfigurationElement) From {
            New EnvironmentConfigurationElement With {.Name = "Default", .VoiceControlFeedbackChannel = 2, .VoiceControlFeedbackVoice = "Anna"},
            New EnvironmentConfigurationElement With {.Name = "Show", .VoiceControlFeedbackChannel = 3, .VoiceControlFeedbackVoice = "Zira"}
        }
    End Function

#End Region


#Region " Tests "

    <TestMethod>
    Public Sub VoiceFeedbackMigration_CurrentEnvironment_ItsValues()
        Dim list = CreateEnvironments()

        Dim source = VoiceFeedbackMigration.FindSource(list, "Show")

        Assert.AreSame(list(1), source)
        Assert.AreEqual(3, source.VoiceControlFeedbackChannel)
        Assert.AreEqual("Zira", source.VoiceControlFeedbackVoice)
    End Sub


    <TestMethod>
    Public Sub VoiceFeedbackMigration_CurrentEnvironmentMissing_First()
        Dim list = CreateEnvironments()

        Assert.AreSame(list(0), VoiceFeedbackMigration.FindSource(list, "Tour"))
    End Sub


    <TestMethod>
    Public Sub VoiceFeedbackMigration_NoEnvironment_Nothing()
        Assert.IsNull(VoiceFeedbackMigration.FindSource(New List(Of EnvironmentConfigurationElement)(), "Show"))
    End Sub


    <TestMethod>
    <DataRow("VoiceControlFeedbackChannel", "0")>
    <DataRow("VoiceControlFeedbackVoice", "")>
    <DataRow("IsVoiceFeedbackGeneral", "False")>
    <DataRow("VoiceFeedbackErrors", "True")>
    <DataRow("VoiceFeedbackWarnings", "False")>
    <DataRow("VoiceFeedbackConfirmations", "True")>
    Public Sub VoiceFeedbackSettings_Default_Ok(name As String, expected As String)
        Dim pi = GetSettingProperty(name)

        Assert.IsNotNull(pi)
        Assert.IsNotNull(pi.GetCustomAttribute(Of UserScopedSettingAttribute)())
        Assert.AreEqual(expected, pi.GetCustomAttribute(Of DefaultSettingValueAttribute)().Value)
    End Sub


    <TestMethod>
    Public Sub AppEnvironmentConfiguration_NoVoiceFeedback_NotPerEnvironment()
        Assert.IsNull(GetType(AppEnvironmentConfiguration).GetProperty("VoiceControlFeedbackChannel"))
        Assert.IsNull(GetType(AppEnvironmentConfiguration).GetProperty("VoiceControlFeedbackVoice"))
    End Sub


    <TestMethod>
    <DataRow("VoiceControlFeedbackChannel")>
    <DataRow("VoiceControlFeedbackVoice")>
    Public Sub EnvironmentConfigurationElement_OldVoiceFeedback_StillReadable(name As String)
        Dim attribute = GetType(EnvironmentConfigurationElement).GetProperty(name).GetCustomAttribute(Of ConfigurationPropertyAttribute)()

        Assert.IsNotNull(attribute)
        Assert.AreEqual(name, attribute.Name)
    End Sub

#End Region

End Class
