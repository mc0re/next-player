using System.Linq;
using Common;
using Microsoft.VisualStudio.TestTools.UnitTesting;


namespace VoiceControlLibraryTests
{
    [TestClass]
    public class VoiceCommandPhraseTests
    {
        [TestMethod]
        public void SplitPhrases_TwoPhrases_Both()
        {
            var result = VoiceCommandConfigItem.SplitPhrases("Pause; Stop");

            CollectionAssert.AreEqual(new[] { "Pause", "Stop" }, result.ToList());
        }


        [TestMethod]
        public void SplitPhrases_SpacesAroundSemicolon_Ignored()
        {
            var result = VoiceCommandConfigItem.SplitPhrases("  Pause  ;   Stop all  ");

            CollectionAssert.AreEqual(new[] { "Pause", "Stop all" }, result.ToList());
        }


        [TestMethod]
        public void SplitPhrases_EmptyParts_Ignored()
        {
            var result = VoiceCommandConfigItem.SplitPhrases(";Pause;; ;Stop;");

            CollectionAssert.AreEqual(new[] { "Pause", "Stop" }, result.ToList());
        }


        [TestMethod]
        public void SplitPhrases_OnePhrase_Unchanged()
        {
            var result = VoiceCommandConfigItem.SplitPhrases("Next");

            CollectionAssert.AreEqual(new[] { "Next" }, result.ToList());
        }


        [TestMethod]
        public void SplitPhrases_RepeatedPhrase_Once()
        {
            var result = VoiceCommandConfigItem.SplitPhrases("Pause; pause; Stop");

            CollectionAssert.AreEqual(new[] { "Pause", "Stop" }, result.ToList());
        }


        [TestMethod]
        [DataRow("")]
        [DataRow("  ")]
        [DataRow(";")]
        [DataRow(null)]
        public void SplitPhrases_NoPhrase_OneEmpty(string text)
        {
            var result = VoiceCommandConfigItem.SplitPhrases(text);

            CollectionAssert.AreEqual(new[] { "" }, result.ToList());
        }


        [TestMethod]
        public void GetPhrases_Setting_SplitsRecognitionText()
        {
            var result = new VoiceCommandConfigItem("StopCommand", "Pause; Stop").GetPhrases();

            CollectionAssert.AreEqual(new[] { "Pause", "Stop" }, result.ToList());
        }
    }
}
