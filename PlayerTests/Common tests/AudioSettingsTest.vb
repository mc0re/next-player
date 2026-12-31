Imports System.Configuration
Imports System.Reflection
Imports AudioChannelLibrary
Imports NextPlayer


<TestClass>
<TestCategory("Output mixer")>
Public Class AudioSettingsTest

#Region " Test utility "

    ''' <summary>
    ''' The user setting of the application (<c>MySettings</c> is Friend); Nothing when there is none.
    ''' </summary>
    Private Shared Function GetSettingProperty(name As String) As PropertyInfo
        Return GetType(AppConfiguration).Assembly.GetType("NextPlayer.MySettings").GetProperty(name)
    End Function


    Private Shared Function CreateSettingsProperty(name As String, propertyType As Type) As SettingsProperty
        Return New SettingsProperty(name) With {
            .PropertyType = propertyType,
            .SerializeAs = SettingsSerializeAs.String
        }
    End Function

#End Region


#Region " Tests "

    <TestMethod>
    Public Sub OneStreamPerSound_Removed()
        Assert.IsNull(GetSettingProperty("OneStreamPerSound"))
        Assert.IsNull(GetType(AppConfiguration).GetProperty("OneStreamPerSound"))
        Assert.IsNull(GetType(AppConfiguration).GetField("OneStreamPerSoundProperty", BindingFlags.Public Or BindingFlags.Static))
    End Sub


    <TestMethod>
    Public Sub ResamplingQualitySetting_Default_High()
        Dim pi = GetSettingProperty(NameOf(AppConfiguration.ResamplingQuality))

        Assert.IsNotNull(pi)
        Assert.IsNotNull(pi.GetCustomAttribute(Of UserScopedSettingAttribute)())
        Assert.AreEqual(GetType(ResamplingQualities), pi.PropertyType)

        Dim text = pi.GetCustomAttribute(Of DefaultSettingValueAttribute)().Value
        Dim loaded As New SettingsPropertyValue(CreateSettingsProperty("ResamplingQuality", GetType(ResamplingQualities))) With {
            .SerializedValue = text
        }

        Assert.AreEqual("High", text)
        Assert.AreEqual(ResamplingQualities.High, CType(loaded.PropertyValue, ResamplingQualities))
    End Sub


    <TestMethod>
    <DataRow(ResamplingQualities.Fast)>
    <DataRow(ResamplingQualities.High)>
    Public Sub ResamplingQualitySetting_SaveLoad_Ok(quality As ResamplingQualities)
        Dim prop = CreateSettingsProperty("ResamplingQuality", GetType(ResamplingQualities))
        Dim saved As New SettingsPropertyValue(prop) With {.PropertyValue = quality}
        Dim loaded As New SettingsPropertyValue(prop) With {.SerializedValue = saved.SerializedValue}

        Assert.AreEqual(quality.ToString(), saved.SerializedValue)
        Assert.AreEqual(quality, CType(loaded.PropertyValue, ResamplingQualities))
    End Sub


    <TestMethod>
    Public Sub AppConfiguration_ResamplingQuality_Enum()
        Dim pi = GetType(AppConfiguration).GetProperty(NameOf(AppConfiguration.ResamplingQuality))

        Assert.AreEqual(GetType(ResamplingQualities), pi.PropertyType)
    End Sub


    <TestMethod>
    Public Sub ShowStartWaitSetting_Default_1500()
        Dim pi = GetSettingProperty(NameOf(AppConfiguration.ShowStartWaitMilliseconds))

        Assert.IsNotNull(pi)
        Assert.IsNotNull(pi.GetCustomAttribute(Of UserScopedSettingAttribute)())
        Assert.AreEqual(GetType(Integer), pi.PropertyType)

        Dim text = pi.GetCustomAttribute(Of DefaultSettingValueAttribute)().Value
        Dim loaded As New SettingsPropertyValue(CreateSettingsProperty("ShowStartWaitMilliseconds", GetType(Integer))) With {
            .SerializedValue = text
        }

        Assert.AreEqual("1500", text)
        Assert.AreEqual(1500, CInt(loaded.PropertyValue))
        Assert.AreEqual(OutputDeviceHosts.DefaultShowStartWaitMilliseconds, CInt(loaded.PropertyValue))
    End Sub


    <TestMethod>
    Public Sub WaveOutBufferSetting_Default_200()
        Dim pi = GetSettingProperty(NameOf(AppConfiguration.WaveOutBufferMilliseconds))

        Assert.IsNotNull(pi)
        Assert.IsNotNull(pi.GetCustomAttribute(Of UserScopedSettingAttribute)())
        Assert.AreEqual(GetType(Integer), pi.PropertyType)

        Dim text = pi.GetCustomAttribute(Of DefaultSettingValueAttribute)().Value
        Dim loaded As New SettingsPropertyValue(CreateSettingsProperty("WaveOutBufferMilliseconds", GetType(Integer))) With {
            .SerializedValue = text
        }

        Assert.AreEqual("200", text)
        Assert.AreEqual(200, CInt(loaded.PropertyValue))
        Assert.AreEqual(WaveOutAudioInterface.DefaultBufferMilliseconds, CInt(loaded.PropertyValue))
    End Sub


    <TestMethod>
    Public Sub KeepOutputsAwakeSetting_Default_False()
        Dim pi = GetSettingProperty(NameOf(AppConfiguration.KeepOutputsAwake))

        Assert.IsNotNull(pi)
        Assert.IsNotNull(pi.GetCustomAttribute(Of UserScopedSettingAttribute)())
        Assert.AreEqual(GetType(Boolean), pi.PropertyType)
        Assert.AreEqual("False", pi.GetCustomAttribute(Of DefaultSettingValueAttribute)().Value)
    End Sub


    <TestMethod>
    Public Sub KeepResampledBelowClippingSetting_Default_True()
        Dim pi = GetSettingProperty(NameOf(AppConfiguration.KeepResampledBelowClipping))

        Assert.IsNotNull(pi)
        Assert.IsNotNull(pi.GetCustomAttribute(Of UserScopedSettingAttribute)())
        Assert.AreEqual(GetType(Boolean), pi.PropertyType)
        Assert.AreEqual("True", pi.GetCustomAttribute(Of DefaultSettingValueAttribute)().Value)
    End Sub

#End Region

End Class
