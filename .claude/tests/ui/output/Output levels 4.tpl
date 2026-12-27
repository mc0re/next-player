<?xml version="1.0"?>
<PlayerActionCollection xmlns:xsd="http://www.w3.org/2001/XMLSchema" xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance" xmlns="http://nextplayer.nikitins.dk">
  <Metadata>
    <PlayerName>NexT Player</PlayerName>
    <PlayerVersion>2.1.2.0</PlayerVersion>
    <PlayerLink>http://nextplayer.nikitins.dk</PlayerLink>
    <FileType>Playlist</FileType>
  </Metadata>
  <Items>
    <PlayerAction xsi:type="PlayerActionComment">
      <IsEnabled>true</IsEnabled>
      <Name>Output level smoke test 4. Press NEXT once...</Name>
      <ExecutionType>MainStopPrev</ExecutionType>
      <DelayType>Manual</DelayType>
      <DelayReference>LastProducer</DelayReference>
      <DelayBefore>0</DelayBefore>
      <HasDuration>false</HasDuration>
      <Duration>0</Duration>
      <Description>Test playlist of the UI smoke test S30 (.claude/tests/ui/smoke-tests.md). One output, "Mono", in front of the listener (0, 1, 0); its link takes both channels of a stereo file (link panning 0). One NEXT plays the whole list: every item plays 2.5 s, the next one starts 3 s after it. The tones come from make-tones.ps1.</Description>
    </PlayerAction>
    <PlayerAction xsi:type="PlayerActionComment">
      <IsEnabled>true</IsEnabled>
      <Name>Q: mono and stereo on one output...</Name>
      <ExecutionType>MainStopPrev</ExecutionType>
      <DelayType>Manual</DelayType>
      <DelayReference>LastProducer</DelayReference>
      <DelayBefore>0</DelayBefore>
      <HasDuration>false</HasDuration>
      <Duration>0</Duration>
      <Description>Peaks: the mono tone 0.7071; the stereo file at balance 0 both channels at gain 0.7071, 0.5 + 0.25 = 0.75 (RMS 0.3953); at balance -1 both at 0.3536, 0.375 (RMS 0.1976): on one output a balance away from the centre lowers the level; in 3D 1 m in front of the output (0, 2, 0), twice as far from the audience centre as the room's edge, both at 0.3536, 0.375 (RMS 0.1976).</Description>
    </PlayerAction>
    <PlayerAction xsi:type="PlayerActionFile">
      <IsEnabled>true</IsEnabled>
      <Name>Q mono</Name>
      <ExecutionType>MainStopPrev</ExecutionType>
      <DelayType>Manual</DelayType>
      <DelayReference>LastProducer</DelayReference>
      <DelayBefore>0</DelayBefore>
      <HasDuration>true</HasDuration>
      <Duration>2500</Duration>
      <FileToPlay>tones/main-441Hz-2.5s.wav</FileToPlay>
      <FileTimestamp>0001-01-01T00:00:00</FileTimestamp>
      <IsMuted>false</IsMuted>
      <Volume>1</Volume>
      <SoundPositionMode>Panning</SoundPositionMode>
      <Balance>0</Balance>
      <X>0</X>
      <Y>0</Y>
      <Z>0</Z>
      <StartPosition>0</StartPosition>
      <StopPosition>0</StopPosition>
    </PlayerAction>
    <PlayerAction xsi:type="PlayerActionFile">
      <IsEnabled>true</IsEnabled>
      <Name>Q stereo</Name>
      <ExecutionType>Parallel</ExecutionType>
      <DelayType>TimedFromStart</DelayType>
      <DelayReference>LastProducer</DelayReference>
      <DelayBefore>3000</DelayBefore>
      <HasDuration>true</HasDuration>
      <Duration>2500</Duration>
      <FileToPlay>tones/stereo-441Hz-L-882Hz-R-2.5s.wav</FileToPlay>
      <FileTimestamp>0001-01-01T00:00:00</FileTimestamp>
      <IsMuted>false</IsMuted>
      <Volume>1</Volume>
      <SoundPositionMode>Panning</SoundPositionMode>
      <Balance>0</Balance>
      <X>0</X>
      <Y>0</Y>
      <Z>0</Z>
      <StartPosition>0</StartPosition>
      <StopPosition>0</StopPosition>
    </PlayerAction>
    <PlayerAction xsi:type="PlayerActionFile">
      <IsEnabled>true</IsEnabled>
      <Name>Q stereo balance -1</Name>
      <ExecutionType>Parallel</ExecutionType>
      <DelayType>TimedFromStart</DelayType>
      <DelayReference>LastProducer</DelayReference>
      <DelayBefore>3000</DelayBefore>
      <HasDuration>true</HasDuration>
      <Duration>2500</Duration>
      <FileToPlay>tones/stereo-441Hz-L-882Hz-R-2.5s.wav</FileToPlay>
      <FileTimestamp>0001-01-01T00:00:00</FileTimestamp>
      <IsMuted>false</IsMuted>
      <Volume>1</Volume>
      <SoundPositionMode>Panning</SoundPositionMode>
      <Balance>-1</Balance>
      <X>0</X>
      <Y>0</Y>
      <Z>0</Z>
      <StartPosition>0</StartPosition>
      <StopPosition>0</StopPosition>
    </PlayerAction>
    <PlayerAction xsi:type="PlayerActionFile">
      <IsEnabled>true</IsEnabled>
      <Name>Q stereo 3D outside front</Name>
      <ExecutionType>Parallel</ExecutionType>
      <DelayType>TimedFromStart</DelayType>
      <DelayReference>LastProducer</DelayReference>
      <DelayBefore>3000</DelayBefore>
      <HasDuration>true</HasDuration>
      <Duration>2500</Duration>
      <FileToPlay>tones/stereo-441Hz-L-882Hz-R-2.5s.wav</FileToPlay>
      <FileTimestamp>0001-01-01T00:00:00</FileTimestamp>
      <IsMuted>false</IsMuted>
      <Volume>1</Volume>
      <SoundPositionMode>Coordinates</SoundPositionMode>
      <Balance>0</Balance>
      <X>0</X>
      <Y>2</Y>
      <Z>0</Z>
      <StartPosition>0</StartPosition>
      <StopPosition>0</StopPosition>
    </PlayerAction>
  </Items>
  <UseSettingsForManual>true</UseSettingsForManual>
  <PresentationFile>
    <FileTimestamp>0001-01-01T00:00:00</FileTimestamp>
  </PresentationFile>
  <AudioLogicalChannels>
    <AudioLogicalChannel>
      <Channel>1</Channel>
      <Description>Whole scene</Description>
      <IsEnabled>true</IsEnabled>
    </AudioLogicalChannel>
  </AudioLogicalChannels>
  <EnvironmentList>
    <PlaylistEnvironmentConfiguration>
      <Name>Default</Name>
      <AudioOutput>
        <Physical>
          <AudioPhysicalChannel>
            <Channel>1</Channel>
            <Description>Mono</Description>
            <IsEnabled>true</IsEnabled>
            <AudioInterface xsi:type="WaveOutAudioInterface">
              <Channels>2</Channels>
              <DeviceNumber>-1</DeviceNumber>
            </AudioInterface>
            <DeviceChannel>1</DeviceChannel>
            <Volume>1</Volume>
            <Delay>0</Delay>
            <ReversedPhase>false</ReversedPhase>
            <X>0</X>
            <Y>1</Y>
            <Z>0</Z>
          </AudioPhysicalChannel>
        </Physical>
        <Links>
          <IsEnabled>true</IsEnabled>
          <Logical>1</Logical>
          <Physical>1</Physical>
          <Volume>1</Volume>
          <Delay>0</Delay>
          <ReversedPhase>false</ReversedPhase>
          <MappingCollection>
            <AudioChannelLinkMapping>
              <NofChannels>2</NofChannels>
              <Panning>0</Panning>
              <MappingList>
                <AudioChannelMappingItem>
                  <IsSet>true</IsSet>
                </AudioChannelMappingItem>
                <AudioChannelMappingItem>
                  <IsSet>true</IsSet>
                </AudioChannelMappingItem>
              </MappingList>
            </AudioChannelLinkMapping>
            <AudioChannelLinkMapping>
              <NofChannels>1</NofChannels>
              <Panning>0</Panning>
              <MappingList>
                <AudioChannelMappingItem>
                  <IsSet>true</IsSet>
                </AudioChannelMappingItem>
              </MappingList>
            </AudioChannelLinkMapping>
          </MappingCollection>
        </Links>
      </AudioOutput>
      <Room>
        <XLeft>1</XLeft>
        <XRight>1</XRight>
        <YFront>1</YFront>
        <YBack>1</YBack>
        <ZAbove>1</ZAbove>
        <ZBelow>0</ZBelow>
        <AudienceLeft>0</AudienceLeft>
        <AudienceRight>0</AudienceRight>
        <AudienceFront>0</AudienceFront>
        <AudienceBack>0</AudienceBack>
      </Room>
    </PlaylistEnvironmentConfiguration>
  </EnvironmentList>
</PlayerActionCollection>