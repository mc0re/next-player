Imports AudioChannelLibrary


<TestClass>
<TestCategory("Wave Out devices")>
Public Class WaveOutDeviceListTest

    <TestMethod>
    <DataRow(3, 2)>
    <DataRow(3, 1)>
    <DataRow(4, 1)>
    <DataRow(5, 2)>
    <DataRow(5, 0)>
    <DataRow(2, 2)>
    Public Sub WaveOutDeviceList_DevicesRemoved_Ok(before As Integer, after As Integer)
        ' Device numbers -1 (the default device), 0, 1, ...
        Dim list = Enumerable.Range(-1, before + 1).
            Select(Function(n) New WaveOutInterfaceInfo With {.DeviceNumber = n}).
            ToList()

        WaveOutAudioInterface.RemoveMissingDevices(list, after)

        CollectionAssert.AreEqual(
            Enumerable.Range(-1, after + 1).ToList(),
            list.Select(Function(d) d.DeviceNumber).ToList())
    End Sub

End Class
