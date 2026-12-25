Imports System.ComponentModel
Imports System.Globalization
Imports System.Runtime.ExceptionServices
Imports System.Threading
Imports System.Windows.Data
Imports WpfResources


<TestClass>
<TestCategory("Converters")>
Public Class RangeLimitConverterTest

#Region " Tests "

    <TestMethod>
    <DataRow(0.5, 0.5)>
    <DataRow(1.0, 1.0)>
    <DataRow(1.1, 1.0)>
    <DataRow(-1.0, -1.0)>
    <DataRow(-1.2, -1.0)>
    Public Sub RangeLimitConverter_Limit_Ok(value As Double, expected As Double)
        Assert.AreEqual(expected, RangeLimitConverter.Limit(value, -1, 1))
    End Sub


    <TestMethod>
    <DataRow(0.2, 0.1, 0.3)>
    <DataRow(0.95, 0.1, 1.0)>
    <DataRow(-0.95, -0.1, -1.0)>
    <DataRow(1.0, 0.1, 1.0)>
    <DataRow(1.5, 0.1, 1.0)>
    <DataRow(1.5, -0.1, 1.0)>
    <DataRow(-3.0, 0.1, -1.0)>
    Public Sub RangeLimitConverter_LimitStep_Ok(balance As Double, delta As Double, expected As Double)
        Assert.AreEqual(expected, RangeLimitConverter.Limit(balance + delta, -1, 1), 0.000001)
    End Sub


    <TestMethod>
    Public Sub RangeLimitConverter_Convert_Unchanged()
        Dim target As New RangeLimitConverter() With {.Minimum = -1, .Maximum = 1}

        Assert.AreEqual(1.5, target.Convert(1.5, GetType(Double), Nothing, CultureInfo.InvariantCulture))
    End Sub


    <TestMethod>
    Public Sub RangeLimitConverter_ConvertBack_Limited()
        Dim target As New RangeLimitConverter() With {.Minimum = -1, .Maximum = 1}

        Assert.AreEqual(1.0, target.ConvertBack(5.0, GetType(Double), Nothing, CultureInfo.InvariantCulture))
        Assert.AreEqual(-1.0, target.ConvertBack(-5.0, GetType(Double), Nothing, CultureInfo.InvariantCulture))
        Assert.AreEqual(0.25, target.ConvertBack(0.25, GetType(Double), Nothing, CultureInfo.InvariantCulture))
    End Sub


    <TestMethod>
    Public Sub RangeLimitConverter_NoLimits_Unchanged()
        Dim target As New RangeLimitConverter()

        Assert.AreEqual(5.0, target.ConvertBack(5.0, GetType(Double), Nothing, CultureInfo.InvariantCulture))
    End Sub


    <TestMethod>
    Public Sub RangeLimitConverter_NumberEditorTyped_SourceAndFieldLimited()
        RunOnSta(
            Sub()
                Dim source As New BalanceSource()
                Dim editor As New NumberEditor()
                editor.SetBinding(NumberEditor.NumberProperty, New Binding(NameOf(BalanceSource.Balance)) With {
                    .Source = source,
                    .Converter = New RangeLimitConverter() With {.Minimum = -1, .Maximum = 1}})

                editor.SetCurrentValue(NumberEditor.NumberProperty, 5.0)

                Assert.AreEqual(1.0, source.Balance)
                Assert.AreEqual(1.0, editor.Number)
            End Sub)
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


    ' A bound balance, as the file action has it.
    Private Class BalanceSource
        Implements INotifyPropertyChanged

        Public Event PropertyChanged As PropertyChangedEventHandler Implements INotifyPropertyChanged.PropertyChanged


        Private mBalance As Double


        Public Property Balance As Double
            Get
                Return mBalance
            End Get
            Set(value As Double)
                mBalance = value
                RaiseEvent PropertyChanged(Me, New PropertyChangedEventArgs(NameOf(Balance)))
            End Set
        End Property

    End Class

#End Region

End Class
