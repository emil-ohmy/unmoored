using NUnit.Framework;

namespace MyGame.Tests
{
    // Every play-mode test runs silent: they play the game (music, swings, the Hold's roar), and it shouldn't be heard
    // over whatever the user is doing meanwhile. Back as it was after.
    [SetUpFixture]
    public sealed class MutedWhileTesting
    {
        [OneTimeSetUp]
        public void Mute() => Settings.Muted = true;

        [OneTimeTearDown]
        public void Unmute() => Settings.Muted = false;
    }
}
