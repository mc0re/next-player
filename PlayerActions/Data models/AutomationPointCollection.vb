Imports System.ComponentModel


''' <summary>
''' This is a sorted by X list of AutomationPoint objects.
''' </summary>
<Serializable>
Public Class AutomationPointCollection
	Inherits BindingList(Of AutomationPoint)

	''' <summary>
	''' The lowest value a point may have: 0 for a volume, -1 for a position; the highest is 1.
	''' </summary>
	''' <remarks>Set by the owner when it creates the list; not saved.</remarks>
	Public Property MinimumY As Single


	Public Shadows Sub Add(pt As AutomationPoint)
		Dim mSortedList = Me.ToList()

		If pt.X < 0 Then pt.X = 0
		If pt.Y < MinimumY Then pt.Y = MinimumY
		If pt.Y > 1 Then pt.Y = 1

		mSortedList.Add(pt)
		mSortedList = mSortedList.OrderBy(Function(p) p.X).ToList()

		RaiseListChangedEvents = False
		MyBase.Clear()

		For Each pt In mSortedList
			MyBase.Add(pt)
		Next

		RaiseListChangedEvents = True
		ResetBindings()
	End Sub

End Class
