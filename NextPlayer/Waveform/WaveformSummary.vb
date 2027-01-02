''' <summary>
''' What the waveform of a file is drawn from at any width, gathered while the file is decoded and far smaller than its
''' samples: per block of samples the sums and the counts of the positive and of the negative values (a zero counts on
''' both sides), and the largest absolute sample.
''' </summary>
''' <remarks>
''' A block holds one sample until <see cref="MaxBlocks"/> blocks are full; then neighbours are merged in pairs, and a
''' block holds twice as many samples. Drawn at a width, a pixel takes the blocks whose middle falls on it: while a
''' block is one sample this is the drawing of every sample; beyond that, a block that straddles the border of two
''' pixels goes to one of them. Built on one thread; read on any thread once <see cref="Complete"/> has run.
''' </remarks>
Public NotInheritable Class WaveformSummary

#Region " Constants "

    ''' <summary>
    ''' The most blocks kept (even): when they are full, they are merged into half as many.
    ''' </summary>
    Public Const MaxBlocks = 65536

#End Region


#Region " Fields "

    Private mPositiveSums As Single() = New Single(MaxBlocks - 1) {}


    Private mPositiveCounts As Integer() = New Integer(MaxBlocks - 1) {}


    Private mNegativeSums As Single() = New Single(MaxBlocks - 1) {}


    Private mNegativeCounts As Integer() = New Integer(MaxBlocks - 1) {}


    ''' <summary>
    ''' The blocks in use; the last one may not be full.
    ''' </summary>
    Private mBlockCount As Integer


    ''' <summary>
    ''' The samples in the last block; equal to <see cref="BlockSize"/> when the next sample starts a new block.
    ''' </summary>
    Private mLastFill As Integer = 1


    Private mBlockSize As Integer = 1


    Private mSampleCount As Long


    Private mMaxSample As Single

#End Region


#Region " Properties "

    ''' <summary>
    ''' The samples of a block: 1, doubled with every merge.
    ''' </summary>
    Public ReadOnly Property BlockSize As Integer
        Get
            Return mBlockSize
        End Get
    End Property


    ''' <summary>
    ''' The samples added.
    ''' </summary>
    Public ReadOnly Property SampleCount As Long
        Get
            Return mSampleCount
        End Get
    End Property


    ''' <summary>
    ''' The largest absolute sample.
    ''' </summary>
    Public ReadOnly Property MaxSample As Single
        Get
            Return mMaxSample
        End Get
    End Property


    ''' <summary>
    ''' The bytes the summary holds.
    ''' </summary>
    Public ReadOnly Property Size As Long
        Get
            Return mPositiveSums.Length * 16L
        End Get
    End Property

#End Region


#Region " API "

    ''' <summary>
    ''' Add the next samples of the file.
    ''' </summary>
    ''' <param name="count">The samples of <paramref name="samples"/> to take, from its start</param>
    Public Sub Add(samples As Single(), count As Integer)
        Dim max = MaxSample

        For i = 0 To count - 1
            If mLastFill = BlockSize Then
                If mBlockCount = MaxBlocks Then MergePairs()

                mBlockCount += 1
                mLastFill = 0
            End If

            Dim k = mBlockCount - 1
            Dim value = samples(i)

            If value > 0 Then
                mPositiveSums(k) += value
                mPositiveCounts(k) += 1
            ElseIf value < 0 Then
                mNegativeSums(k) += value
                mNegativeCounts(k) += 1
            Else
                mPositiveCounts(k) += 1
                mNegativeCounts(k) += 1
            End If

            max = Math.Max(max, Math.Abs(value))
            mLastFill += 1
        Next

        mMaxSample = max
        mSampleCount += count
    End Sub


    ''' <summary>
    ''' All samples are added: the room of the blocks not used is given back.
    ''' </summary>
    Public Sub Complete()
        Array.Resize(mPositiveSums, mBlockCount)
        Array.Resize(mPositiveCounts, mBlockCount)
        Array.Resize(mNegativeSums, mBlockCount)
        Array.Resize(mNegativeCounts, mBlockCount)
    End Sub


    ''' <summary>
    ''' The outline of the waveform at the width: with fewer samples than half the pixels the line through the samples,
    ''' otherwise the means of the positive values from left to right, then the means of the negative ones back.
    ''' </summary>
    ''' <remarks>X in pixels (0 to <paramref name="outWidth"/>), Y the sample value.</remarks>
    Public Function GetPoints(outWidth As Integer) As List(Of Point)
        Dim pts As New List(Of Point)()
        Dim inWidth = SampleCount

        If inWidth * 2 < outWidth Then
            ' Show as line: so few samples are one per block
            For k = 0 To mBlockCount - 1
                Dim outX = CInt(GetMiddle(k) / inWidth * outWidth)
                pts.Add(New Point(outX, (CDbl(mPositiveSums(k)) + mNegativeSums(k)) / GetBlockSamples(k)))
            Next
        Else
            ' Show as area between positive and negative lines
            Dim posValuesSum(outWidth) As Double
            Dim posValuesCnt(outWidth) As Integer
            Dim negValuesSum(outWidth) As Double
            Dim negValuesCnt(outWidth) As Integer

            For k = 0 To mBlockCount - 1
                Dim outX = CInt(GetMiddle(k) / inWidth * outWidth)
                posValuesSum(outX) += mPositiveSums(k)
                posValuesCnt(outX) += mPositiveCounts(k)
                negValuesSum(outX) += mNegativeSums(k)
                negValuesCnt(outX) += mNegativeCounts(k)
            Next

            pts.Add(New Point(0, 0))

            For posX = 0 To outWidth - 1
                If posValuesCnt(posX) = 0 Then Continue For
                pts.Add(New Point(posX, posValuesSum(posX) / posValuesCnt(posX)))
            Next

            For negX = outWidth - 1 To 0 Step -1
                If negValuesCnt(negX) = 0 Then Continue For
                pts.Add(New Point(negX, negValuesSum(negX) / negValuesCnt(negX)))
            Next

            pts.Add(New Point(0, 0))
        End If

        Return pts
    End Function

#End Region


#Region " Utility "

    ''' <summary>
    ''' Merge the blocks in pairs: half as many blocks of twice the size.
    ''' </summary>
    ''' <remarks>Only when every block is full.</remarks>
    Private Sub MergePairs()
        Const Half = MaxBlocks \ 2

        For k = 0 To Half - 1
            mPositiveSums(k) = mPositiveSums(2 * k) + mPositiveSums(2 * k + 1)
            mPositiveCounts(k) = mPositiveCounts(2 * k) + mPositiveCounts(2 * k + 1)
            mNegativeSums(k) = mNegativeSums(2 * k) + mNegativeSums(2 * k + 1)
            mNegativeCounts(k) = mNegativeCounts(2 * k) + mNegativeCounts(2 * k + 1)
        Next

        Array.Clear(mPositiveSums, Half, Half)
        Array.Clear(mPositiveCounts, Half, Half)
        Array.Clear(mNegativeSums, Half, Half)
        Array.Clear(mNegativeCounts, Half, Half)

        mBlockCount = Half
        mBlockSize *= 2
        mLastFill = mBlockSize
    End Sub


    ''' <summary>
    ''' The samples of the block: the last one may not be full.
    ''' </summary>
    Private Function GetBlockSamples(k As Integer) As Integer
        Return If(k = mBlockCount - 1, mLastFill, BlockSize)
    End Function


    ''' <summary>
    ''' The position of the block's middle in samples (the sample itself for a block of one).
    ''' </summary>
    Private Function GetMiddle(k As Integer) As Double
        Return CDbl(k) * BlockSize + (GetBlockSamples(k) - 1) / 2
    End Function

#End Region

End Class
