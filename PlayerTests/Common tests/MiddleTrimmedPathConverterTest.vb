Imports System.Globalization
Imports System.Runtime.ExceptionServices
Imports System.Threading
Imports System.Windows.Controls
Imports WpfResources


<TestClass>
<TestCategory("Converters")>
Public Class MiddleTrimmedPathConverterTest

#Region " Tests "

    <TestMethod>
    Public Sub TrimMiddle_Fits_Unchanged()
        Dim result = MiddleTrimmedPathConverter.TrimMiddle("C:\Shows\Hamlet 2026", Function(s) s.Length <= 100)

        Assert.AreEqual("C:\Shows\Hamlet 2026", result)
    End Sub


    <TestMethod>
    <DataRow("C:\Users\Mike\Documents\Theatre\2025\The Cherry Orchard", 40, "C:\...\Theatre\2025\The Cherry Orchard")>
    <DataRow("\\NAS\Sound\Tests\Long folder name\Sub", 25, "\\NAS\Sound\...\Sub")>
    <DataRow("D:\a\b\c\Last", 3, "D:\...\Last")>
    <DataRow("E:\Backup\Hamlet 2026\Act one", 20, "E:\...\Act one")>
    Public Sub TrimMiddle_TooLong_MiddleFoldersLeftOut(path As String, maxLength As Integer, expected As String)
        Dim result = MiddleTrimmedPathConverter.TrimMiddle(path, Function(s) s.Length <= maxLength)

        Assert.AreEqual(expected, result)
    End Sub


    <TestMethod>
    Public Sub TrimMiddle_OnePart_Unchanged()
        Dim result = MiddleTrimmedPathConverter.TrimMiddle("D:\Averylongfoldername", Function(s) s.Length <= 5)

        Assert.AreEqual("D:\Averylongfoldername", result)
    End Sub


    <TestMethod>
    Public Sub TrimMiddle_Empty_Empty()
        Dim result = MiddleTrimmedPathConverter.TrimMiddle("", Function(s) s.Length <= 5)

        Assert.AreEqual("", result)
    End Sub


    <TestMethod>
    Public Sub Convert_NoTextBlock_PrefixAndPath()
        Dim conv As New MiddleTrimmedPathConverter()

        Dim result = conv.Convert({"C:\a\b", 10.0, Nothing, "Not found: "}, GetType(String), Nothing, CultureInfo.InvariantCulture)

        Assert.AreEqual("Not found: C:\a\b", result)
    End Sub


    <TestMethod>
    Public Sub Convert_NarrowTextBlock_LastFolderKept()
        Dim result As Object = Nothing

        RunOnSta(
            Sub()
                Dim conv As New MiddleTrimmedPathConverter()
                Dim textBlock As New TextBlock()

                result = conv.Convert({"D:\a\b\c\Last", 1.0, textBlock, "Not found: "}, GetType(String), Nothing, CultureInfo.InvariantCulture)
            End Sub)

        Assert.AreEqual("Not found: D:\...\Last", result)
    End Sub


    <TestMethod>
    Public Sub Convert_WideTextBlock_Unchanged()
        Dim result As Object = Nothing

        RunOnSta(
            Sub()
                Dim conv As New MiddleTrimmedPathConverter()
                Dim textBlock As New TextBlock()

                result = conv.Convert({"D:\a\b\c\Last", 10000.0, textBlock, "Not found: "}, GetType(String), Nothing, CultureInfo.InvariantCulture)
            End Sub)

        Assert.AreEqual("Not found: D:\a\b\c\Last", result)
    End Sub

#End Region


#Region " Utility "

    ' WPF elements need an STA thread and the MSTest threads are MTA.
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

#End Region

End Class
