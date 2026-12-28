Imports System.Windows
Imports WpfResources


''' <summary>
''' The position of the add mark in the playlist: the gap above an item, or under the last one.
''' </summary>
<TestClass>
<TestCategory("Controls")>
Public Class PlaylistAddMarkTest

#Region " Tests "

    <TestMethod>
    <DataRow(0, 3, 0.0)>
    <DataRow(1, 3, 40.0)>
    <DataRow(2, 3, 80.0)>
    <DataRow(3, 3, 120.0)>
    <DataRow(0, 0, 0.0)>
    Public Sub GetAddMarkOffset_Index_Ok(index As Integer, count As Integer, expected As Double)
        Dim result = PlaylistControl.GetAddMarkOffset(index, count, AddressOf GetRowBounds)

        Assert.IsTrue(result.HasValue)
        Assert.AreEqual(expected, result.Value, 0.001)
    End Sub


    <TestMethod>
    <DataRow(-1, 3)>
    <DataRow(4, 3)>
    <DataRow(1, 0)>
    Public Sub GetAddMarkOffset_OutOfRange_Nothing(index As Integer, count As Integer)
        Dim result = PlaylistControl.GetAddMarkOffset(index, count, AddressOf GetRowBounds)

        Assert.IsFalse(result.HasValue)
    End Sub


    <TestMethod>
    Public Sub GetAddMarkOffset_NotLaidOut_Nothing()
        Dim getBounds As Func(Of Integer, Rect?) = Function(i) Nothing

        Assert.IsFalse(PlaylistControl.GetAddMarkOffset(1, 3, getBounds).HasValue)
        Assert.IsFalse(PlaylistControl.GetAddMarkOffset(3, 3, getBounds).HasValue)
    End Sub

#End Region


#Region " Utility "

    Private Shared Function GetRowBounds(index As Integer) As Rect?
        Return New Rect(0, index * 40, 200, 40)
    End Function

#End Region

End Class
