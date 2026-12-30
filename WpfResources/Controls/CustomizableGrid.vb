Imports System.ComponentModel
Imports System.Windows.Media


''' <summary>
''' Typedef for a list of column definitions.
''' </summary>
Public Class ColumnDefinitionList
	Inherits List(Of ColumnDefinition)

End Class


''' <summary>
''' A grid with a property, accepting a style-defined collection of
''' <see cref="ColumnDefinition"/> objects.
''' </summary>
Public Class CustomizableGrid
	Inherits Grid

#Region " Fields "

	''' <summary>
	''' The cells this grid has hidden for <see cref="HiddenColumnTags"/>, to be shown again.
	''' </summary>
	Private ReadOnly mHiddenCells As New HashSet(Of UIElement)()

#End Region


#Region " ColumnDefList dependency property "

	Public Shared ReadOnly Property ColumnDefListProperty As DependencyProperty = DependencyProperty.Register(
		NameOf(ColumnDefList), GetType(ColumnDefinitionList), GetType(CustomizableGrid),
		New FrameworkPropertyMetadata(New PropertyChangedCallback(AddressOf OnColumnDefListChanged)))


	Public Property ColumnDefList As ColumnDefinitionList
		Get
			Return CType(GetValue(ColumnDefListProperty), ColumnDefinitionList)
		End Get
		Set(value As ColumnDefinitionList)
			SetValue(ColumnDefListProperty, value)
		End Set
	End Property


	Private Shared Sub OnColumnDefListChanged(obj As DependencyObject, args As DependencyPropertyChangedEventArgs)
		Dim this = DirectCast(obj, CustomizableGrid)
		Dim cols = DirectCast(args.NewValue, ColumnDefinitionList)

		this.ColumnDefinitions.Clear()

		' Add copies of original definitions to avoid multiple parents.
		For Each def In cols
			this.ColumnDefinitions.Add(
				New ColumnDefinition With {
					.Width = def.Width,
					.MaxWidth = def.MaxWidth, .MinWidth = def.MinWidth,
					.SharedSizeGroup = def.SharedSizeGroup,
					.Tag = def.Tag
				})
		Next

		this.ApplyHiddenColumns()
	End Sub

#End Region


#Region " HiddenColumnTags attached dependency property "

	Public Shared ReadOnly HiddenColumnTagsProperty As DependencyProperty = DependencyProperty.RegisterAttached(
		NameOf(HiddenColumnTags), GetType(String), GetType(CustomizableGrid),
		New FrameworkPropertyMetadata(Nothing, FrameworkPropertyMetadataOptions.Inherits,
									  New PropertyChangedCallback(AddressOf OnHiddenColumnTagsChanged)))


	''' <summary>
	''' The tags of the columns to hide, separated by commas: a column of <see cref="ColumnDefList"/> whose Tag is one
	''' of them gets no width and its cells are hidden.
	''' </summary>
	''' <remarks>
	''' Inherited: set it on a control and every grid in its template follows. The hidden cells are still measured, so
	''' their <see cref="UIElement.DesiredSize"/> tells the width the column would need.
	''' </remarks>
	<Category("Layout"), Description("Tags of the columns to hide, separated by commas")>
	Public Property HiddenColumnTags As String
		Get
			Return CStr(GetValue(HiddenColumnTagsProperty))
		End Get
		Set(value As String)
			SetValue(HiddenColumnTagsProperty, value)
		End Set
	End Property


	Public Shared Sub SetHiddenColumnTags(element As DependencyObject, value As String)
		element.SetValue(HiddenColumnTagsProperty, value)
	End Sub


	Public Shared Function GetHiddenColumnTags(element As DependencyObject) As String
		Return CStr(element.GetValue(HiddenColumnTagsProperty))
	End Function


	Private Shared Sub OnHiddenColumnTagsChanged(obj As DependencyObject, args As DependencyPropertyChangedEventArgs)
		TryCast(obj, CustomizableGrid)?.ApplyHiddenColumns()
	End Sub

#End Region


#Region " Padding dependency property "

	Public Shared ReadOnly Property PaddingProperty As DependencyProperty = DependencyProperty.Register(
		NameOf(Padding), GetType(Thickness), GetType(CustomizableGrid),
		New FrameworkPropertyMetadata(New PropertyChangedCallback(AddressOf OnPaddingChanged)))


	Public Property Padding As Thickness
		Get
			Return CType(GetValue(PaddingProperty), Thickness)
		End Get
		Set(value As Thickness)
			SetValue(PaddingProperty, value)
		End Set
	End Property


	Private Shared Sub OnPaddingChanged(obj As DependencyObject, args As DependencyPropertyChangedEventArgs)
		Dim this = DirectCast(obj, CustomizableGrid)
		this.UpdateLayout()
	End Sub

#End Region


#Region " Init and clean-up "

	Public Sub OnLoaded() Handles Me.Loaded
		BindMarginToPadding()
		ApplyHiddenColumns()
	End Sub

#End Region


#Region " Hiding columns "

	''' <summary>
	''' Give the columns tagged in <see cref="HiddenColumnTags"/> no width and hide their cells; show the others as
	''' <see cref="ColumnDefList"/> defines them.
	''' </summary>
	''' <remarks>
	''' A hidden column keeps its Width (Auto or star) and loses its shared size group, so the grid still measures its
	''' cells. Cells are hidden, not collapsed: a collapsed cell would not be measured.
	''' </remarks>
	Private Sub ApplyHiddenColumns()
		Dim defs = ColumnDefList
		If defs Is Nothing OrElse defs.Count <> ColumnDefinitions.Count Then Return

		Dim tags = If(HiddenColumnTags, String.Empty).Split(","c).Select(Function(tag) tag.Trim()).ToList()
		Dim hiddenColumns As New HashSet(Of Integer)()

		For idx = 0 To defs.Count - 1
			Dim def = defs(idx)
			Dim col = ColumnDefinitions(idx)
			Dim tag = TryCast(def.Tag, String)
			Dim isHidden = Not String.IsNullOrEmpty(tag) AndAlso tags.Contains(tag)

			If isHidden Then
				hiddenColumns.Add(idx)
			End If

			col.MinWidth = If(isHidden, 0, def.MinWidth)
			col.MaxWidth = If(isHidden, 0, def.MaxWidth)
			col.SharedSizeGroup = If(isHidden, Nothing, def.SharedSizeGroup)
		Next

		For Each cell In Children.OfType(Of UIElement)()
			If hiddenColumns.Contains(GetColumn(cell)) Then
				mHiddenCells.Add(cell)
				cell.SetCurrentValue(VisibilityProperty, Visibility.Hidden)
			ElseIf mHiddenCells.Remove(cell) Then
				cell.SetCurrentValue(VisibilityProperty, Visibility.Visible)
			End If
		Next
	End Sub

#End Region


#Region " Padding children "

	''' <summary>
	''' Go through all visual children and bind their Margin property
	''' to <see cref="Padding"/>.
	''' </summary>
	Private Sub BindMarginToPadding()
		Dim childCount = VisualTreeHelper.GetChildrenCount(Me)

		For i = 0 To childCount - 1
			Dim child = VisualTreeHelper.GetChild(Me, i)
			Dim MarginProperty = GetMarginProperty(child)

			'  If we have a margin property, bind it to the padding.
			If MarginProperty IsNot Nothing Then
				'  Create the binding.
				Dim binding As New Binding() With {
					.Source = Me,
					.Path = New PropertyPath(NameOf(Padding))
				}

				' Bind the child's margin to the grid's padding.
				BindingOperations.SetBinding(child, MarginProperty, binding)
			End If
		Next
	End Sub


	''' <summary>
	''' Find Margin property descriptor.
	''' </summary>
	Private Shared Function GetMarginProperty(obj As DependencyObject) As DependencyProperty
		For Each prop In TypeDescriptor.GetProperties(obj).Cast(Of PropertyDescriptor)()
			Dim dpd = DependencyPropertyDescriptor.FromProperty(prop)

			'  Have we found the margin?
			If dpd IsNot Nothing AndAlso dpd.Name = NameOf(Margin) Then
				Return dpd.DependencyProperty
			End If
		Next

		Return Nothing
	End Function

#End Region

End Class
