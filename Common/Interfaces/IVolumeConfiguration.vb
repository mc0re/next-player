Public Interface IVolumeConfiguration

	Property VolumePrecision As Single


	Property BalancePrecision As Single


	''' <summary>
	''' How long a start and a change of volume, panning or mute blend in [ms]; 0: at once.
	''' </summary>
	''' <remarks>Read on any thread (the player threads).</remarks>
	ReadOnly Property VolumeBlendMilliseconds As Integer


	''' <summary>
	''' How long a pause, a resume and a stop fade out or in [ms]; 0: at once.
	''' </summary>
	''' <remarks>Read on any thread (the player threads).</remarks>
	ReadOnly Property StopFadeMilliseconds As Integer

End Interface
