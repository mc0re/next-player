Imports System.ComponentModel
Imports System.IO
Imports System.Runtime.ExceptionServices
Imports System.Threading
Imports System.Windows.Controls
Imports System.Windows.Controls.Primitives
Imports System.Windows.Data
Imports System.Windows.Threading
Imports System.Xml.Serialization
Imports AudioChannelLibrary
Imports Common


<TestClass>
<TestCategory("Audio configuration")>
Public Class AudioInterfaceTest

    <TestInitialize>
    Public Sub Setup()
        SetupTestIo()
        InterfaceMapper.SetInstance(Of IMessageLog)(New TestMessageLog())
        InterfaceMapper.SetInstance(Of IVolumeConfiguration)(New TestConfig())
    End Sub


    <TestMethod>
    Public Sub AsioAudioInterface_DriverName_DeviceDisplayName()
        Dim asio As New AsioAudioInterface With {.DriverName = "My ASIO"}
        Assert.AreEqual("My ASIO", asio.DeviceDisplayName)

        asio.DriverName = ""
        Assert.IsNull(asio.DeviceDisplayName)
    End Sub


    <TestMethod>
    Public Sub AsioAudioInterface_DriverNameChanged_DeviceDisplayNameRaised()
        Dim asio As New AsioAudioInterface()
        Dim raised As New List(Of String)()
        AddHandler asio.PropertyChanged, Sub(sender, e) raised.Add(e.PropertyName)

        asio.DriverName = "My ASIO"

        CollectionAssert.Contains(raised, "DeviceDisplayName")
    End Sub


    <TestMethod>
    Public Sub WaveOutAudioInterface_DefaultDevice_DefaultName()
        Assert.AreEqual("Default windows device", New WaveOutAudioInterface().DeviceDisplayName)
    End Sub


    <TestMethod>
    Public Sub WaveOutAudioInterface_ChosenDevice_SavedName()
        Dim waveOut As New WaveOutAudioInterface With {.DeviceNumber = 50, .DeviceName = "USB Audio"}
        Assert.AreEqual("USB Audio", waveOut.DeviceDisplayName)
    End Sub


    <TestMethod>
    Public Sub WasapiAudioInterface_UnknownDevice_NoDisplayName()
        Dim wasapi As New WasapiAudioInterface With {.DeviceId = "id-none"}
        Assert.IsNull(wasapi.DeviceDisplayName)
    End Sub


    <TestMethod>
    Public Sub DirectSoundAudioInterface_UnknownDevice_NoDisplayName()
        Dim directSound As New DirectSoundAudioInterface With {.DeviceGuid = Guid.NewGuid()}
        Assert.IsNull(directSound.DeviceDisplayName)
    End Sub


    <TestMethod>
    Public Sub AudioOutputInterfaces_Xml_DeviceDisplayNameNotWritten()
        Dim asioXml = ToXml(New AsioAudioInterface With {.DriverName = "My ASIO"})
        Dim waveOutXml = ToXml(New WaveOutAudioInterface With {.DeviceNumber = 50, .DeviceName = "USB Audio"})
        Dim channelXml = ToXml(New AudioPhysicalChannel With {.AudioInterface = New AsioAudioInterface With {.DriverName = "My ASIO"}})

        Assert.IsFalse(asioXml.Contains("DeviceDisplayName"))
        Assert.IsFalse(waveOutXml.Contains("DeviceDisplayName"))
        Assert.IsFalse(channelXml.Contains("DeviceDisplayName"))
    End Sub


    Private Shared Function ToXml(Of T)(value As T) As String
        Dim serializer As New XmlSerializer(GetType(T))

        Using writer As New StringWriter()
            serializer.Serialize(writer, value)
            Return writer.ToString()
        End Using
    End Function


    <TestMethod>
    Public Sub WaveOutFindDevice_SameNumberSameName_SameNumber()
        Assert.AreEqual(1, WaveOutAudioInterface.FindDevice(1, "B", {"A", "B", "C"}).Value)
    End Sub


    <TestMethod>
    Public Sub WaveOutFindDevice_Moved_NewNumber()
        Assert.AreEqual(1, WaveOutAudioInterface.FindDevice(2, "B", {"A", "B"}).Value)
    End Sub


    <TestMethod>
    Public Sub WaveOutFindDevice_Missing_Nothing()
        Assert.IsFalse(WaveOutAudioInterface.FindDevice(1, "X", {"A", "B"}).HasValue)
    End Sub


    <TestMethod>
    Public Sub WaveOutFindDevice_SameNames_SavedNumberFirst()
        Assert.AreEqual(2, WaveOutAudioInterface.FindDevice(2, "USB", {"USB", "A", "USB"}).Value)
    End Sub


    <TestMethod>
    Public Sub WaveOutAudioInterface_XmlRoundTrip_DeviceNameKept()
        Dim serializer As New XmlSerializer(GetType(WaveOutAudioInterface))
        Dim writer As New StringWriter()
        serializer.Serialize(writer, New WaveOutAudioInterface With {.DeviceNumber = 50, .DeviceName = "USB Audio"})
        Dim xml = writer.ToString()

        Assert.IsTrue(xml.Contains("<DeviceName>USB Audio</DeviceName>"))

        Dim loaded = CType(serializer.Deserialize(New StringReader(xml)), WaveOutAudioInterface)

        Assert.AreEqual(50, loaded.DeviceNumber)
        Assert.AreEqual("USB Audio", loaded.DeviceName)
    End Sub


    <TestMethod>
    Public Sub WaveOutAudioInterface_OldXmlWithoutName_Loads()
        Dim serializer As New XmlSerializer(GetType(WaveOutAudioInterface))
        Dim xml = "<WaveOutAudioInterface><Channels>2</Channels><DeviceNumber>-1</DeviceNumber></WaveOutAudioInterface>"

        Dim loaded = CType(serializer.Deserialize(New StringReader(xml)), WaveOutAudioInterface)

        Assert.AreEqual(-1, loaded.DeviceNumber)
        Assert.IsNull(loaded.DeviceName)
        Assert.AreEqual(2, loaded.Channels)
    End Sub


    <TestMethod>
    Public Sub WaveOutAudioInterface_NameFromNumber_TakenOnce()
        Dim wo As New WaveOutAudioInterface With {.DeviceNumber = 0}

        Assert.AreEqual(wo.DeviceName, wo.TakeNameFromNumber())
        Assert.IsNull(wo.TakeNameFromNumber())
    End Sub


    <TestMethod>
    Public Sub WaveOutAudioInterface_SavedNameAfterNumber_NothingTaken()
        Dim serializer As New XmlSerializer(GetType(WaveOutAudioInterface))
        Dim xml = "<WaveOutAudioInterface><Channels>2</Channels><DeviceNumber>0</DeviceNumber><DeviceName>USB Audio</DeviceName></WaveOutAudioInterface>"

        Dim loaded = CType(serializer.Deserialize(New StringReader(xml)), WaveOutAudioInterface)

        Assert.IsNull(loaded.TakeNameFromNumber())
    End Sub


    <TestMethod>
    Public Sub WaveOutAudioInterface_MissingDevice_ReportedOnce()
        Dim wo As New WaveOutAudioInterface With {.DeviceNumber = 50, .DeviceName = "No such device 7Q"}

        Dim first = wo.CheckDevice()
        Dim second = wo.CheckDevice()

        Assert.IsNotNull(first)
        Assert.Contains("No such device 7Q", first)
        Assert.Contains("is not connected; it stays silent", first)
        Assert.IsNull(second)
        Assert.AreEqual(50, wo.DeviceNumber)
        Assert.IsTrue(wo.IsDeviceMissing)
    End Sub


    <TestMethod>
    Public Sub WaveOutAudioInterface_DefaultDevice_NothingToCheck()
        Dim wo As New WaveOutAudioInterface()

        Assert.AreEqual(-1, wo.DeviceNumber)
        Assert.IsNull(wo.DeviceName)
        Assert.IsNull(wo.CheckDevice())
    End Sub


    <TestMethod>
    Public Sub DirectSoundAudioInterface_UnknownDevice_NoPlayer()
        Dim ds As New DirectSoundAudioInterface With {.DeviceGuid = Guid.NewGuid()}

        Assert.IsNull(ds.CreatePlayer())
    End Sub


    <TestMethod>
    Public Sub AsioAudioInterface_NoApplication_Constructed()
        Dim asio As New AsioAudioInterface()

        Assert.AreEqual("", asio.DriverName)
    End Sub


    <TestMethod>
    Public Sub WasapiAudioInterface_SelectDevice_NothingKeepsId()
        Dim wasapi As New WasapiAudioInterface With {.DeviceId = "id-B"}

        wasapi.SelectDeviceCommand.Execute(Nothing)
        Assert.AreEqual("id-B", wasapi.DeviceId)

        wasapi.SelectDeviceCommand.Execute("id-A")
        Assert.AreEqual("id-A", wasapi.DeviceId)
    End Sub


    <TestMethod>
    Public Sub AsioAudioInterface_SelectDevice_NothingKeepsName()
        Dim asio As New AsioAudioInterface With {.DriverName = "My ASIO"}

        asio.SelectDeviceCommand.Execute(Nothing)
        Assert.AreEqual("My ASIO", asio.DriverName)

        asio.SelectDeviceCommand.Execute("Other")
        Assert.AreEqual("Other", asio.DriverName)
    End Sub


    <TestMethod>
    Public Sub WasapiAudioInterface_DeviceLeavesBox_IdKept()
        RunOnSta(
            Sub()
                Dim list As New BindingList(Of WasapiInterfaceInfo) From {
                    New WasapiInterfaceInfo With {.Id = "id-A", .Name = "Speakers"},
                    New WasapiInterfaceInfo With {.Id = "id-B", .Name = "USB"}}
                Dim wasapi As New WasapiAudioInterface With {.DeviceId = "id-B"}
                Dim combo As New ComboBox With {.ItemsSource = list, .SelectedValuePath = "Id"}
                combo.SetBinding(
                    Selector.SelectedValueProperty,
                    New Binding("DeviceId") With {.Source = wasapi, .Mode = BindingMode.OneWay})
                AddHandler combo.SelectionChanged, Sub(s, e) wasapi.SelectDeviceCommand.Execute(combo.SelectedValue)
                Pump()

                Assert.AreEqual("id-B", combo.SelectedValue)

                list.RemoveAt(1)
                Pump()

                Assert.AreEqual("id-B", wasapi.DeviceId)

                combo.SelectedIndex = 0
                Pump()

                Assert.AreEqual("id-A", wasapi.DeviceId)
            End Sub)
    End Sub


    <TestMethod>
    Public Sub AudioPhysicalChannel_AudioInterfaceNothing_Throws()
        Dim ph As New AudioPhysicalChannel()

        Assert.ThrowsExactly(Of ArgumentNullException)(Sub() ph.AudioInterface = Nothing)
    End Sub


    <TestMethod>
    Public Sub ChannelBase_DescriptionNothing_HashCode()
        Dim ph As New AudioPhysicalChannel With {.Description = Nothing}

        ph.GetHashCode()
    End Sub


    Private Shared Sub RunOnSta(action As Action)
        Dim failure As Exception = Nothing
        Dim worker As New Thread(
            Sub()
                Try
                    action()
                Catch ex As Exception
                    failure = ex
                End Try
            End Sub)

        worker.SetApartmentState(ApartmentState.STA)
        worker.Start()
        worker.Join()

        If failure IsNot Nothing Then ExceptionDispatchInfo.Capture(failure).Throw()
    End Sub


    Private Shared Sub Pump()
        Dim frame As New DispatcherFrame()
        Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.ContextIdle, New Action(Sub() frame.Continue = False))
        Dispatcher.PushFrame(frame)
    End Sub

End Class
