Imports Common


Public Class TestConfig
	Implements IVolumeConfiguration

	Public Property BalancePrecision As Single = 0.01F Implements IVolumeConfiguration.BalancePrecision


	Public Property VolumePrecision As Single = 0.01F Implements IVolumeConfiguration.VolumePrecision


	''' <summary>
	''' 100 ms: at 44.1 kHz one read of 4410 frames, as the tests read.
	''' </summary>
	Public Property VolumeBlendMilliseconds As Integer = 100 Implements IVolumeConfiguration.VolumeBlendMilliseconds


	Public Property EffectStepMilliseconds As Integer = 100 Implements IVolumeConfiguration.EffectStepMilliseconds


	Public Property StopFadeMilliseconds As Integer = 30 Implements IVolumeConfiguration.StopFadeMilliseconds

End Class
