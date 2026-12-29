Imports System.Runtime.ExceptionServices
Imports System.Threading
Imports System.Windows
Imports System.Windows.Data
Imports System.Windows.Media
Imports WpfResources


<TestClass>
<TestCategory("Skins")>
Public Class ColorDragRulesTest

    <TestMethod>
    <DataRow(0.0, 0.0, False)>
    <DataRow(4.0, 0.0, False)>
    <DataRow(-4.0, 3.0, False)>
    <DataRow(4.5, 0.0, True)>
    <DataRow(-4.5, 0.0, True)>
    <DataRow(0.0, 3.5, True)>
    <DataRow(0.0, -3.5, True)>
    Public Sub IsDragMove_Cases_Ok(dx As Double, dy As Double, expected As Boolean)
        Dim start As New Point(10, 20)

        Assert.AreEqual(expected, ColorDragRules.IsDragMove(start, New Point(start.X + dx, start.Y + dy), 4, 3))
    End Sub


    <TestMethod>
    Public Sub CreateData_GetColor_AlphaKept()
        Dim dragged = Color.FromArgb(&H80, &H10, &H20, &H30)

        Assert.AreEqual(dragged, ColorDragRules.GetColor(ColorDragRules.CreateData(dragged)).Value)
    End Sub


    <TestMethod>
    Public Sub CreateData_Format_PrivateOnly()
        Dim data = ColorDragRules.CreateData(Colors.Red)

        CollectionAssert.AreEqual(New String() {ColorDragRules.DataFormatName}, data.GetFormats(False))
        Assert.IsFalse(data.GetDataPresent(DataFormats.Text))
    End Sub


    <TestMethod>
    Public Sub GetColor_Text_Nothing()
        Dim data As New DataObject(DataFormats.Text, "#FF102030")

        Assert.IsNull(ColorDragRules.GetColor(data))
    End Sub


    <TestMethod>
    Public Sub GetColor_UnreadableValue_Nothing()
        Dim data As New DataObject(ColorDragRules.DataFormatName, "no colour")

        Assert.IsNull(ColorDragRules.GetColor(data))
    End Sub


    <TestMethod>
    Public Sub GetColor_NoData_Nothing()
        Assert.IsNull(ColorDragRules.GetColor(Nothing))
    End Sub


    <TestMethod>
    <DataRow(False, True, DragDropEffects.Copy)>
    <DataRow(True, True, DragDropEffects.None)>
    <DataRow(False, False, DragDropEffects.None)>
    Public Sub GetDropEffect_ColorData_Ok(isSource As Boolean, isEditable As Boolean, expected As DragDropEffects)
        Assert.AreEqual(expected, ColorDragRules.GetDropEffect(ColorDragRules.CreateData(Colors.Red), isSource, isEditable))
    End Sub


    <TestMethod>
    Public Sub GetDropEffect_Text_None()
        Dim data As New DataObject(DataFormats.Text, "#FF102030")

        Assert.AreEqual(DragDropEffects.None, ColorDragRules.GetDropEffect(data, False, True))
    End Sub


    <TestMethod>
    Public Sub DropColor_EditableBox_SkinSettingChanged()
        RunOnSta(
            Sub()
                Dim skin As New SkinConfiguration()
                Dim box = CreateBox(skin, EditModes.Edit)
                Dim dragged = Color.FromArgb(&H80, &H10, &H20, &H30)

                Assert.IsTrue(box.DropColor(ColorDragRules.CreateData(dragged)))

                Assert.AreEqual(dragged, box.EditedColor)
                Assert.AreEqual(dragged, skin.FrameColor)
                Assert.IsTrue(skin.HasUnsavedChanges)
                Assert.IsNotNull(BindingOperations.GetBindingExpression(box, ColorEditorControl.EditedColorProperty))
            End Sub)
    End Sub


    <TestMethod>
    Public Sub DropColor_ReadOnlyBox_Unchanged()
        RunOnSta(
            Sub()
                Dim skin As New SkinConfiguration()
                Dim before = skin.FrameColor
                Dim box = CreateBox(skin, EditModes.ReadOnly)

                Assert.IsFalse(box.DropColor(ColorDragRules.CreateData(Colors.Red)))

                Assert.AreEqual(before, skin.FrameColor)
                Assert.IsFalse(skin.HasUnsavedChanges)
            End Sub)
    End Sub


    <TestMethod>
    Public Sub DropColor_Text_Unchanged()
        RunOnSta(
            Sub()
                Dim skin As New SkinConfiguration()
                Dim before = skin.FrameColor
                Dim box = CreateBox(skin, EditModes.Edit)

                Assert.IsFalse(box.DropColor(New DataObject(DataFormats.Text, "#FFFF0000")))

                Assert.AreEqual(before, skin.FrameColor)
                Assert.IsFalse(skin.HasUnsavedChanges)
            End Sub)
    End Sub


#Region " Utility "

    ' A colour box bound to the frame colour of the skin, as the skin editor binds its boxes.
    Private Shared Function CreateBox(skin As SkinConfiguration, mode As EditModes) As ColorEditorControl
        Dim box As New ColorEditorControl() With {.EditMode = mode}
        box.SetBinding(ColorEditorControl.EditedColorProperty, New Binding(NameOf(SkinConfiguration.FrameColor)) With {.Source = skin})

        Return box
    End Function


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
