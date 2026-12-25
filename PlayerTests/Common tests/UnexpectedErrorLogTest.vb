Imports System.IO
Imports System.Threading.Tasks
Imports NextPlayer


''' <summary>
''' Counting, de-duplication and texts of the unexpected errors of a session.
''' </summary>
<TestClass>
<TestCategory("UnexpectedErrorLog")>
Public Class UnexpectedErrorLogTest

#Region " Tests "

    <TestMethod>
    Public Sub New_NoErrors_Ok()
        Dim log As New UnexpectedErrorLog()

        Assert.IsFalse(log.HasErrors)
        Assert.AreEqual(0, log.DistinctCount)
        Assert.AreEqual(0, log.TotalCount)
    End Sub


    <TestMethod>
    Public Sub Add_First_ReturnsTrue()
        Dim log As New UnexpectedErrorLog()

        Assert.IsTrue(log.Add(CaptureAtA("Object is gone.")))

        Assert.IsTrue(log.HasErrors)
        Assert.AreEqual(1, log.DistinctCount)
        Assert.AreEqual(1, log.TotalCount)
    End Sub


    <TestMethod>
    Public Sub Add_SameSiteOtherMessage_CountedOnce()
        Dim log As New UnexpectedErrorLog()

        Assert.IsTrue(log.Add(CaptureAtA("Index 1")))
        Assert.IsFalse(log.Add(CaptureAtA("Index 2")))

        Assert.AreEqual(1, log.DistinctCount)
        Assert.AreEqual(2, log.TotalCount)
    End Sub


    <TestMethod>
    Public Sub Add_SameTypeOtherSite_Distinct()
        Dim log As New UnexpectedErrorLog()

        Assert.IsTrue(log.Add(CaptureAtA("x")))
        Assert.IsTrue(log.Add(CaptureAtB("x")))

        Assert.AreEqual(2, log.DistinctCount)
        Assert.AreEqual(2, log.TotalCount)
    End Sub


    <TestMethod>
    Public Sub Add_OtherInnerException_Distinct()
        Dim log As New UnexpectedErrorLog()

        Assert.IsTrue(log.Add(CaptureWrapped(CaptureAtA("x"))))
        Assert.IsTrue(log.Add(CaptureWrapped(CaptureAtB("x"))))
        Assert.IsFalse(log.Add(CaptureWrapped(CaptureAtA("y"))))

        Assert.AreEqual(2, log.DistinctCount)
        Assert.AreEqual(3, log.TotalCount)
    End Sub


    <TestMethod>
    Public Sub Add_SameSiteOtherCaller_Distinct()
        Dim log As New UnexpectedErrorLog()

        Assert.IsTrue(log.Add(CaptureViaC()))
        Assert.IsTrue(log.Add(CaptureAtA("x")))
        Assert.IsTrue(log.Add(CaptureViaD()))
        Assert.IsFalse(log.Add(CaptureAtA("y")))
        Assert.IsFalse(log.Add(CaptureViaC()))

        Assert.AreEqual(3, log.DistinctCount)
        Assert.AreEqual(5, log.TotalCount)
    End Sub


    <TestMethod>
    Public Sub Add_SameSiteOtherCallerInARow_CountedOnce()
        Dim log As New UnexpectedErrorLog()

        Assert.IsTrue(log.Add(CaptureViaC()))
        Assert.IsFalse(log.Add(CaptureViaD()))

        Assert.AreEqual(1, log.DistinctCount)
        Assert.AreEqual(2, log.TotalCount)
    End Sub


    <TestMethod>
    Public Sub GetSiteKey_Ok()
        Dim key = UnexpectedErrorLog.GetSiteKey(CaptureViaC())

        Assert.AreEqual(key, UnexpectedErrorLog.GetSiteKey(CaptureViaD()))
        Assert.AreNotEqual(key, UnexpectedErrorLog.GetSiteKey(CaptureAtA("x")))
        Assert.AreNotEqual(UnexpectedErrorLog.GetSiteKey(New InvalidOperationException("a")),
                           UnexpectedErrorLog.GetSiteKey(New InvalidOperationException("b")))
    End Sub


    <TestMethod>
    Public Sub GetKey_NotThrown_UsesMessage()
        Dim key = UnexpectedErrorLog.GetKey(New InvalidOperationException("a"))

        Assert.AreEqual(key, UnexpectedErrorLog.GetKey(New InvalidOperationException("a")))
        Assert.AreNotEqual(key, UnexpectedErrorLog.GetKey(New InvalidOperationException("b")))
        Assert.AreNotEqual(key, UnexpectedErrorLog.GetKey(New ArgumentException("a")))
    End Sub


    <TestMethod>
    Public Sub Add_Nothing_Throws()
        Dim log As New UnexpectedErrorLog()

        Assert.ThrowsExactly(Of ArgumentNullException)(Sub() log.Add(Nothing))
    End Sub


    <TestMethod>
    Public Sub IsFatal_Ok()
        Assert.IsTrue(UnexpectedErrorLog.IsFatal(New OutOfMemoryException()))
        Assert.IsTrue(UnexpectedErrorLog.IsFatal(
            New Reflection.TargetInvocationException(New InvalidOperationException("x", New AccessViolationException()))))
        Assert.IsFalse(UnexpectedErrorLog.IsFatal(New InvalidOperationException("x", New ArgumentException())))
    End Sub


    <TestMethod>
    Public Sub GetMessageLine_FullStop_Ok()
        Dim line = UnexpectedErrorLog.GetMessageLine(New InvalidOperationException("Object is gone."))

        Assert.AreEqual("Unexpected error: Object is gone. See the log.", line)
    End Sub


    <TestMethod>
    Public Sub GetShortMessage_Inner_UsesInnermost()
        Dim ex As New InvalidOperationException("Outer", New InvalidCastException("Inner text"))

        Assert.AreEqual("Inner text", UnexpectedErrorLog.GetShortMessage(ex))
    End Sub


    <TestMethod>
    Public Sub GetShortMessage_MultiLine_FirstLine()
        Assert.AreEqual("First line", UnexpectedErrorLog.GetShortMessage(
            New InvalidOperationException("First line." & vbCrLf & "Second")))
        Assert.AreEqual("Text", UnexpectedErrorLog.GetShortMessage(
            New InvalidOperationException(vbCrLf & "  Text  " & vbLf & "More")))
    End Sub


    <TestMethod>
    Public Sub GetShortMessage_Long_Shortened()
        Dim result = UnexpectedErrorLog.GetShortMessage(New InvalidOperationException(New String("x"c, 200)))

        Assert.AreEqual(New String("x"c, 147) & "...", result)
        Assert.AreEqual(UnexpectedErrorLog.MaxMessageLength, result.Length)
    End Sub


    <TestMethod>
    Public Sub GetShortMessage_EmptyMessage_TypeName()
        Assert.AreEqual("InvalidOperationException", UnexpectedErrorLog.GetShortMessage(New InvalidOperationException("")))
    End Sub


    <TestMethod>
    Public Sub GetClosingText_OneError_Ok()
        Dim log As New UnexpectedErrorLog()
        log.Add(CaptureAtA("Object is gone."))

        Dim expected = "An unexpected error occurred during this session. The player kept running." & NL & NL &
            "- Object is gone" & NL & NL &
            "Details are in the log:" & NL & "C:\Temp\NextPlayer.log"
        Assert.AreEqual(expected, log.GetClosingText("C:\Temp\NextPlayer.log"))
    End Sub


    <TestMethod>
    Public Sub GetStartupFailureText_Ok()
        Dim ex As New InvalidOperationException("Outer", New FileNotFoundException("Skin file is missing."))

        Dim expected = "The player could not start: Skin file is missing." & NL & NL &
            "Details are in the log:" & NL & "C:\Temp\NextPlayer.log"
        Assert.AreEqual(expected, UnexpectedErrorLog.GetStartupFailureText(ex, "C:\Temp\NextPlayer.log"))
    End Sub


    <TestMethod>
    Public Sub GetClosingText_OneErrorRepeated_Ok()
        Dim log As New UnexpectedErrorLog()
        log.Add(CaptureAtA("Object is gone."))
        log.Add(CaptureAtA("Object is gone."))
        log.Add(CaptureAtA("Object is gone."))

        Dim expected = "An unexpected error occurred 3 times during this session. The player kept running." & NL & NL &
            "- Object is gone (3 times)" & NL & NL &
            "Details are in the log:" & NL & "log.txt"
        Assert.AreEqual(expected, log.GetClosingText("log.txt"))
    End Sub


    <TestMethod>
    Public Sub GetClosingText_TwoErrors_Ok()
        Dim log As New UnexpectedErrorLog()
        log.Add(CaptureAtA("Object is gone."))
        log.Add(CaptureArgument("Bad value"))
        log.Add(CaptureAtA("Object is gone."))

        Dim expected = "2 unexpected errors occurred during this session, 3 times in all. The player kept running." & NL & NL &
            "- Object is gone (2 times)" & NL &
            "- Bad value" & NL & NL &
            "Details are in the log:" & NL & "log.txt"
        Assert.AreEqual(expected, log.GetClosingText("log.txt"))
    End Sub


    <TestMethod>
    Public Sub GetClosingText_MoreThanMax_Ok()
        Dim log As New UnexpectedErrorLog()

        For i = 1 To 7
            log.Add(New InvalidOperationException("Error " & i))
        Next

        Dim text = log.GetClosingText("log.txt")

        Assert.IsTrue(text.StartsWith("7 unexpected errors occurred during this session, 7 times in all."))

        For i = 1 To 5
            Assert.Contains(NL & "- Error " & i & NL, text)
        Next

        Assert.DoesNotContain("Error 6", text)
        Assert.DoesNotContain("Error 7", text)
        Assert.Contains(NL & "- and 2 more" & NL, text)
    End Sub


    <TestMethod>
    Public Sub GetSummary_Ok()
        Dim log As New UnexpectedErrorLog()
        log.Add(CaptureAtA("Object is gone."))
        log.Add(CaptureAtA("Object is gone."))
        log.Add(CaptureArgument("Bad value"))

        Assert.AreEqual("2 x System.InvalidOperationException: Object is gone; 1 x System.ArgumentException: Bad value",
                        log.GetSummary())
    End Sub


    <TestMethod>
    Public Sub FindLogFile_RolledFiles_Newest()
        Dim folder = Path.Combine(Path.GetTempPath(), "UnexpectedErrorLogTest_" & Guid.NewGuid().ToString("N"))
        Directory.CreateDirectory(folder)

        Try
            Dim now = DateTime.UtcNow
            Dim files = {("NextPlayer.log", 2), ("NextPlayer_001.log", 1), ("Other.log", 0)}

            For Each entry In files
                Dim fileName = Path.Combine(folder, entry.Item1)
                File.WriteAllText(fileName, "x")
                File.SetLastWriteTimeUtc(fileName, now.AddMinutes(-entry.Item2))
            Next

            Dim found = UnexpectedErrorLog.FindLogFile(Path.Combine(folder, "NextPlayer.log"))

            Assert.AreEqual(Path.Combine(folder, "NextPlayer_001.log"), found)

        Finally
            Directory.Delete(folder, True)
        End Try
    End Sub


    <TestMethod>
    Public Sub FindLogFile_NoFiles_Configured()
        Dim configured = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"), "NextPlayer.log")

        Assert.AreEqual(configured, UnexpectedErrorLog.FindLogFile(configured))
        Assert.AreEqual("", UnexpectedErrorLog.FindLogFile(""))
    End Sub


    <TestMethod>
    Public Sub Add_Parallel_CountsAll()
        Dim log As New UnexpectedErrorLog()
        Dim ex As New InvalidOperationException("Same")

        Parallel.For(0, 1000, Sub(i) log.Add(ex))

        Assert.AreEqual(1, log.DistinctCount)
        Assert.AreEqual(1000, log.TotalCount)
    End Sub

#End Region


#Region " Utility "

    Private Shared ReadOnly NL As String = Environment.NewLine


    Private Shared Function CaptureAtA(message As String) As Exception
        Try
            Throw New InvalidOperationException(message)
        Catch ex As Exception
            Return ex
        End Try
    End Function


    Private Shared Function CaptureAtB(message As String) As Exception
        Try
            Throw New InvalidOperationException(message)
        Catch ex As Exception
            Return ex
        End Try
    End Function


    Private Shared Function CaptureViaC() As Exception
        Try
            ThrowShared()
            Return Nothing
        Catch ex As Exception
            Return ex
        End Try
    End Function


    Private Shared Function CaptureViaD() As Exception
        Try
            ThrowShared()
            Return Nothing
        Catch ex As Exception
            Return ex
        End Try
    End Function


    Private Shared Sub ThrowShared()
        Throw New InvalidOperationException("Shared site")
    End Sub


    Private Shared Function CaptureArgument(message As String) As Exception
        Try
            Throw New ArgumentException(message)
        Catch ex As Exception
            Return ex
        End Try
    End Function


    Private Shared Function CaptureWrapped(inner As Exception) As Exception
        Try
            Throw New InvalidOperationException("Outer", inner)
        Catch ex As Exception
            Return ex
        End Try
    End Function

#End Region

End Class
