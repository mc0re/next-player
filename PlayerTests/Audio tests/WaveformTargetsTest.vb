Imports System.Windows
Imports NextPlayer


<TestClass>
<TestCategory("Waveform")>
Public Class WaveformTargetsTest

#Region " Fields "

    Private mRefreshed As List(Of DependencyObject)


    Private mSut As WaveformTargets

#End Region


#Region " Init and clean-up "

    <TestInitialize>
    Public Sub InitTest()
        mRefreshed = New List(Of DependencyObject)()
        mSut = New WaveformTargets(Sub(target) mRefreshed.Add(target))
    End Sub

#End Region


#Region " Tests "

    <TestMethod>
    Public Sub WaveformTargets_FileComputed_OnlyItsElementsRefreshed()
        Dim a1 As New DependencyObject()
        Dim a2 As New DependencyObject()
        Dim b1 As New DependencyObject()
        mSut.Register("a.wav", a1)
        mSut.Register("a.wav", a2)
        mSut.Register("b.wav", b1)

        mSut.Refresh("a.wav")

        CollectionAssert.AreEquivalent({a1, a2}, mRefreshed)
    End Sub


    <TestMethod>
    Public Sub WaveformTargets_ElementShowsOtherFile_NotRefreshedForOldFile()
        Dim a1 As New DependencyObject()
        mSut.Register("a.wav", a1)
        mSut.Register("b.wav", a1)

        mSut.Refresh("a.wav")

        Assert.AreEqual(0, mRefreshed.Count)

        mSut.Refresh("b.wav")

        CollectionAssert.AreEqual({a1}, mRefreshed)
    End Sub


    <TestMethod>
    Public Sub WaveformTargets_RegisteredTwice_RefreshedOnce()
        Dim a1 As New DependencyObject()
        mSut.Register("a.wav", a1)
        mSut.Register("a.wav", a1)

        mSut.Refresh("a.wav")

        CollectionAssert.AreEqual({a1}, mRefreshed)
    End Sub


    <TestMethod>
    Public Sub WaveformTargets_UnknownFile_NothingRefreshed()
        mSut.Register("a.wav", New DependencyObject())

        mSut.Refresh("other.wav")

        Assert.AreEqual(0, mRefreshed.Count)
    End Sub

#End Region

End Class
