using Atagi.Game.Core;
using NUnit.Framework;

namespace Atagi.Tests
{
    public sealed class LaunchArgumentsTests
    {
        [Test]
        public void ParsesSpaceSeparatedArguments()
        {
            var args = LaunchArguments.Parse(new[]
            {
                "C:/Games/Atagi/Atagi.exe", "-nick", "Дени_Закри", "-server", "Chechnya", "-launcherPid", "4242"
            });

            Assert.AreEqual("Дени_Закри", args.Nickname);
            Assert.AreEqual("Chechnya", args.ServerName);
            Assert.AreEqual(4242, args.LauncherPid);
            Assert.IsTrue(args.StartedByLauncher);
        }

        [Test]
        public void ParsesEqualsArguments()
        {
            var args = LaunchArguments.Parse(new[] { "Atagi.exe", "--nick=Дени_Закри", "--server=Chechnya" });

            Assert.AreEqual("Дени_Закри", args.Nickname);
            Assert.AreEqual("Chechnya", args.ServerName);
        }

        [Test]
        public void ParsesQuotedNickname()
        {
            var args = LaunchArguments.Parse(new[] { "Atagi.exe", "-nick", "\"Дени_Закри\"" });

            Assert.AreEqual("Дени_Закри", args.Nickname);
        }

        [Test]
        public void EmptyArgumentsFallBackToDefaults()
        {
            var args = LaunchArguments.Parse(new[] { "Atagi.exe" });

            Assert.IsEmpty(args.Nickname);
            Assert.AreEqual(LaunchArguments.DefaultServer, args.ServerName);
            Assert.AreEqual(0, args.LauncherPid);
            Assert.IsFalse(args.StartedByLauncher);
        }

        [Test]
        public void ServerIsOptional()
        {
            var args = LaunchArguments.Parse(new[] { "Atagi.exe", "-nick", "Дени_Закри" });

            Assert.AreEqual(LaunchArguments.DefaultServer, args.ServerName);
        }
    }
}
