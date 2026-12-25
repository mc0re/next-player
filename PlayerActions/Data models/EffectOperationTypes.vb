''' <summary>
''' How an effect combines its value with its targets' volume (volume effect) or position (panning effect).
''' </summary>
Public Enum EffectOperationTypes

	''' <summary>
	''' The effect is bypassed: its targets get their own volume or position;
	''' previous effects of the same kind are ignored.
	''' </summary>
	Bypass

	''' <summary>
	''' The effect's value replaces the volume or the position;
	''' previous effects of the same kind are ignored.
	''' </summary>
	Assign

	''' <summary>
	''' Applied to the target's own value: the volume is multiplied by the effect's value,
	''' the position shifted by it; previous effects of the same kind are ignored.
	''' </summary>
	Multiply

	''' <summary>
	''' Applied on top of the previous effects of the same kind: the volume they reached
	''' is multiplied by the effect's value, the position they reached is shifted by it.
	''' </summary>
	ChainMultiply

End Enum
