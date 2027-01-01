using System;
using System.Collections.Generic;
using System.IO;
using Common;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using VoiceControlLibrary;


namespace VoiceControlLibraryTests
{
    [TestClass]
    public class SpeechSynthesizerTests
    {
        [TestMethod]
        public void Speak_VoiceControlOff_Played()
        {
            var vc = new Mock<IVoiceConfiguration>()
                    .SetupProperty(v => v.IsVoiceControlEnabled, false)
                    .SetupProperty(v => v.VoiceControlFeedbackChannel, 5)
                    .SetupProperty(v => v.VoiceControlFeedbackVoice, "Microsoft David Desktop");
            var pl = new Mock<IVoicePlayer>();

            var channel = 0;
            pl.Setup(p => p.PlayAndForget(It.IsAny<Stream>(), It.IsAny<int>()))
                .Callback<Stream, int>((s, ch) => { channel = ch; });

            InterfaceMapper.SetInstance(vc.Object);
            InterfaceMapper.SetInstance(pl.Object);

            var sut = new SpeechSynthesizerControl();
            sut.Setup();
            sut.Speak("Test");
            Assert.IsTrue(sut.WhenSpoken().Wait(10000), "Not rendered.");
            Assert.AreEqual(5, channel);
        }


        [TestMethod]
        public void Speak_David()
        {
            var vc = new Mock<IVoiceConfiguration>()
                    .SetupProperty(v => v.IsVoiceControlEnabled, true)
                    .SetupProperty(v => v.VoiceControlFeedbackChannel, 5)
                    .SetupProperty(v => v.VoiceControlFeedbackVoice, "Microsoft David Desktop");
            var pl = new Mock<IVoicePlayer>();
            
            var channel = 0;
            Stream input = null;
            pl.Setup(p => p.PlayAndForget(It.IsAny<Stream>(), It.IsAny<int>()))
                .Callback<Stream, int>((s, ch) => { input = s; channel = ch; });

            InterfaceMapper.SetInstance(vc.Object);
            InterfaceMapper.SetInstance(pl.Object);

            var sut = new SpeechSynthesizerControl();
            sut.Setup();
            sut.Speak("Test");
            Assert.IsTrue(sut.WhenSpoken().Wait(10000), "Not rendered.");
            Assert.AreEqual(5, channel);
            Assert.AreEqual(116816, input?.Length);
        }


        [TestMethod]
        public void Speak_Mix()
        {
            var vc = new Mock<IVoiceConfiguration>()
                    .SetupProperty(v => v.IsVoiceControlEnabled, true)
                    .SetupProperty(v => v.VoiceControlFeedbackChannel, 5)
                    .SetupProperty(v => v.VoiceControlFeedbackVoice, "Microsoft David Desktop");
            var pl = new Mock<IVoicePlayer>();

            var channel = 0;
            Stream input = null;
            pl.Setup(p => p.PlayAndForget(It.IsAny<Stream>(), It.IsAny<int>()))
                .Callback<Stream, int>((s, ch) => { input = s; channel = ch; });

            InterfaceMapper.SetInstance(vc.Object);
            InterfaceMapper.SetInstance(pl.Object);

            var sut = new SpeechSynthesizerControl();
            sut.Setup();
            sut.Speak("Test 1 Тест 2 Test 3");
            Assert.IsTrue(sut.WhenSpoken().Wait(10000), "Not rendered.");
            Assert.AreEqual(5, channel);
            Assert.AreEqual(415274, input?.Length);
        }


        [TestMethod]
        public void Speak_NoChannel_NothingRendered()
        {
            var vc = new Mock<IVoiceConfiguration>()
                    .SetupProperty(v => v.IsVoiceControlEnabled, true)
                    .SetupProperty(v => v.VoiceControlFeedbackChannel, 0)
                    .SetupProperty(v => v.VoiceControlFeedbackVoice, "Microsoft David Desktop");
            var pl = new Mock<IVoicePlayer>();

            InterfaceMapper.SetInstance(vc.Object);
            InterfaceMapper.SetInstance(pl.Object);

            var sut = new SpeechSynthesizerControl();
            sut.Setup();
            sut.Speak("Test");

            Assert.IsTrue(sut.WhenSpoken().IsCompleted);
            pl.Verify(p => p.PlayAndForget(It.IsAny<Stream>(), It.IsAny<int>()), Times.Never());
        }


        [TestMethod]
        public void Speak_ThreePhrases_PlayedInOrder()
        {
            var vc = new Mock<IVoiceConfiguration>()
                    .SetupProperty(v => v.IsVoiceControlEnabled, true)
                    .SetupProperty(v => v.VoiceControlFeedbackChannel, 5)
                    .SetupProperty(v => v.VoiceControlFeedbackVoice, "Microsoft David Desktop");
            var pl = new Mock<IVoicePlayer>();

            var lengths = new List<long>();
            pl.Setup(p => p.PlayAndForget(It.IsAny<Stream>(), It.IsAny<int>()))
                .Callback<Stream, int>((s, ch) => { lock (lengths) { lengths.Add(s.Length); } });

            InterfaceMapper.SetInstance(vc.Object);
            InterfaceMapper.SetInstance(pl.Object);

            var sut = new SpeechSynthesizerControl();
            sut.Setup();
            sut.Speak("A.");
            sut.Speak("A somewhat longer phrase.");
            sut.Speak("A much longer phrase than both of the ones before it, spoken last.");
            Assert.IsTrue(sut.WhenSpoken().Wait(10000), "Not rendered.");

            lock (lengths)
            {
                Assert.AreEqual(3, lengths.Count);
                Assert.IsTrue(lengths[0] < lengths[1] && lengths[1] < lengths[2], string.Join(", ", lengths));
            }
        }


        [TestMethod]
        public void Setup_PlayerUsed_Disposed()
        {
            var vc = new Mock<IVoiceConfiguration>()
                    .SetupProperty(v => v.IsVoiceControlEnabled, true)
                    .SetupProperty(v => v.VoiceControlFeedbackChannel, 5)
                    .SetupProperty(v => v.VoiceControlFeedbackVoice, "Microsoft David Desktop");
            var pl = new Mock<IVoicePlayer>();
            var disposable = pl.As<IDisposable>();

            InterfaceMapper.SetInstance(vc.Object);
            InterfaceMapper.SetInstance(pl.Object);

            var sut = new SpeechSynthesizerControl();
            sut.Setup();
            sut.Speak("Test");
            Assert.IsTrue(sut.WhenSpoken().Wait(10000), "Not rendered.");

            sut.Setup();

            disposable.Verify(d => d.Dispose(), Times.Once());
        }
    }
}
