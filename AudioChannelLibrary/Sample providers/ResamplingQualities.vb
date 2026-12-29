''' <summary>
''' How a sound whose sample rate differs from its device's is converted (<see cref="SincResampler"/>).
''' </summary>
Public Enum ResamplingQualities

    ''' <summary>
    ''' A filter of 64 taps: flat to 20 kHz, about 4 % of a processor core per stereo sound.
    ''' </summary>
    High


    ''' <summary>
    ''' A filter of 16 taps: half the processor time, the highest notes up to 2.5 dB quieter.
    ''' </summary>
    Fast

End Enum
