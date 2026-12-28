''' <summary>
''' When a command contains a parameter, what type of paramerer is it.
''' </summary>
''' <remarks></remarks>
Public Enum CommandParameterTypes
	None
	ParallelIndex
	ItemIndex

	''' <summary>The number of a row of the recent playlists, while that list is shown.</summary>
	RecentIndex
End Enum
