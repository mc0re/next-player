Imports AudioChannelLibrary
Imports NextPlayer


<TestClass>
<TestCategory("Audio configuration")>
Public Class MappingRowsRulesTest

#Region " Tests "

    <TestMethod>
    Public Sub MappingRows_LowerChangedRow_No_KeepsNumberAndRows()
        Dim lnk = CreateLink(6)
        lnk.MappingCollection.First(Function(m) m.NofChannels = 6).MappingList(0).IsSet = False
        Dim q As New TestQuestion With {.Answer = False}

        Dim result = MappingRowsRules.SetMaxInputs(lnk, 4, AddressOf q.Ask)

        Assert.IsFalse(result)
        Assert.AreEqual(6, lnk.MaxInputs)
        Assert.AreEqual(6, lnk.MappingCollection.Count)
        Assert.IsFalse(lnk.MappingCollection.First(Function(m) m.NofChannels = 6).MappingList(0).IsSet)
        CollectionAssert.AreEqual({"Remove the mapping rows for 5 and 6 channels?"}, q.Questions)
    End Sub


    <TestMethod>
    Public Sub MappingRows_LowerChangedRow_Yes_RemovesRows()
        Dim lnk = CreateLink(6)
        lnk.MappingCollection.First(Function(m) m.NofChannels = 6).MappingList(0).IsSet = False
        Dim q As New TestQuestion With {.Answer = True}

        Dim result = MappingRowsRules.SetMaxInputs(lnk, 4, AddressOf q.Ask)

        Assert.IsTrue(result)
        Assert.AreEqual(4, lnk.MaxInputs)
        Assert.AreEqual(4, lnk.MappingCollection.Count)
        Assert.AreEqual(4, lnk.MappingCollection.Max(Function(m) m.NofChannels))
        Assert.AreEqual(1, q.Questions.Count)
    End Sub


    <TestMethod>
    Public Sub MappingRows_Raise_DoesNotAsk()
        Dim lnk = CreateLink(4)
        lnk.MappingCollection.First(Function(m) m.NofChannels = 4).MappingList(0).IsSet = False
        Dim q As New TestQuestion With {.Answer = False}

        Dim result = MappingRowsRules.SetMaxInputs(lnk, 6, AddressOf q.Ask)

        Assert.IsTrue(result)
        Assert.AreEqual(6, lnk.MaxInputs)
        Assert.AreEqual(6, lnk.MappingCollection.Count)
        Assert.AreEqual(0, q.Questions.Count)
        Assert.IsFalse(lnk.MappingCollection.First(Function(m) m.NofChannels = 4).MappingList(0).IsSet)
    End Sub


    <TestMethod>
    Public Sub MappingRows_LowerDefaultRows_DoesNotAsk()
        Dim lnk = CreateLink(6)
        Dim q As New TestQuestion With {.Answer = False}

        Dim result = MappingRowsRules.SetMaxInputs(lnk, 3, AddressOf q.Ask)

        Assert.IsTrue(result)
        Assert.AreEqual(3, lnk.MaxInputs)
        Assert.AreEqual(3, lnk.MappingCollection.Count)
        Assert.AreEqual(0, q.Questions.Count)
    End Sub


    <TestMethod>
    Public Sub MappingRows_LowerDefaultRowsWithLinkPanning_DoesNotAsk()
        Dim lnk As New AudioChannelLink With {.Logical = 1, .Physical = 1, .DefaultPanning = -1}
        lnk.MaxInputs = 5
        Dim q As New TestQuestion With {.Answer = False}

        Dim result = MappingRowsRules.SetMaxInputs(lnk, 2, AddressOf q.Ask)

        Assert.IsTrue(result)
        Assert.AreEqual(0, q.Questions.Count)
        Assert.AreEqual(2, lnk.MappingCollection.Count)
    End Sub


    <TestMethod>
    Public Sub MappingRows_LowerChangedBalance_Asks()
        Dim lnk = CreateLink(4)
        lnk.MappingCollection.First(Function(m) m.NofChannels = 3).Panning = 0.5F
        Dim q As New TestQuestion With {.Answer = False}

        Dim result = MappingRowsRules.SetMaxInputs(lnk, 2, AddressOf q.Ask)

        Assert.IsFalse(result)
        Assert.AreEqual(4, lnk.MappingCollection.Count)
        CollectionAssert.AreEqual({"Remove the mapping rows for 3 and 4 channels?"}, q.Questions)
    End Sub


    <TestMethod>
    <DataRow(5, "Remove the mapping row for 6 channels?")>
    <DataRow(4, "Remove the mapping rows for 5 and 6 channels?")>
    <DataRow(2, "Remove the mapping rows for 3 to 6 channels?")>
    Public Sub MappingRows_Lower_Question(maxInputs As Integer, expected As String)
        Dim lnk = CreateLink(6)
        lnk.MappingCollection.First(Function(m) m.NofChannels = 6).MappingList(0).IsSet = False
        Dim q As New TestQuestion With {.Answer = False}

        MappingRowsRules.SetMaxInputs(lnk, maxInputs, AddressOf q.Ask)

        CollectionAssert.AreEqual({expected}, q.Questions)
    End Sub

#End Region


#Region " Utility "

    Private Shared Function CreateLink(maxInputs As Integer) As AudioChannelLink
        Dim lnk As New AudioChannelLink With {.Logical = 1, .Physical = 1}
        lnk.MaxInputs = maxInputs

        Return lnk
    End Function

#End Region

End Class
