using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using VesselExplorer.Core;

namespace VesselExplorer.Tests
{
    public class EventBusTests
    {
        [SetUp]
        public void SetUp() => EventBus.Clear();

        [TearDown]
        public void TearDown() => EventBus.Clear();

        [Test]
        public void Publish_ReachesSubscriber()
        {
            var received = 0;
            EventBus.Subscribe<int>(evt => received += evt);

            EventBus.Publish(7);

            Assert.AreEqual(7, received);
        }

        [Test]
        public void Publish_ReachesAllSubscribersInOrder()
        {
            var order = "";
            EventBus.Subscribe<string>(evt => order += "A");
            EventBus.Subscribe<string>(evt => order += "B");

            EventBus.Publish("x");

            Assert.AreEqual("AB", order);
        }

        [Test]
        public void Unsubscribe_StopsDelivery()
        {
            var received = 0;
            System.Action<int> handler = evt => received += evt;
            EventBus.Subscribe(handler);

            EventBus.Publish(1);
            EventBus.Unsubscribe(handler);
            EventBus.Publish(1);

            Assert.AreEqual(1, received);
        }

        [Test]
        public void HandlerException_DoesNotBreakOtherHandlers()
        {
            LogAssert.Expect(LogType.Exception, "InvalidOperationException: boom");
            var received = 0;
            EventBus.Subscribe<int>(_ => throw new System.InvalidOperationException("boom"));
            EventBus.Subscribe<int>(evt => received += evt);

            EventBus.Publish(3);

            Assert.AreEqual(3, received);
        }

        [Test]
        public void Subscribe_IgnoresDuplicateHandler()
        {
            System.Action<int> handler = _ => { };
            EventBus.Subscribe(handler);
            EventBus.Subscribe(handler);

            Assert.AreEqual(1, EventBus.SubscriberCount<int>());
        }
    }

    public class GameManagerStateTests
    {
        GameObject _go;

        [SetUp]
        public void SetUp()
        {
            EventBus.Clear();
            _go = new GameObject("GameManagerTest");
        }

        [TearDown]
        public void TearDown()
        {
            EventBus.Clear();
            Object.DestroyImmediate(_go);
        }

        [Test]
        public void SetState_FromBoot_ChangesStateAndPublishes()
        {
            var gm = _go.AddComponent<GameManager>();
            AppStateChanged received = default;
            var calls = 0;
            EventBus.Subscribe<AppStateChanged>(evt =>
            {
                received = evt;
                calls++;
            });

            Assert.IsTrue(gm.SetState(AppState.Lab));
            Assert.AreEqual(AppState.Lab, gm.State);
            Assert.AreEqual(1, calls);
            Assert.AreEqual(AppState.Boot, received.Previous);
            Assert.AreEqual(AppState.Lab, received.Current);
        }

        [Test]
        public void SetState_SameState_ReturnsFalseAndPublishesNothing()
        {
            var gm = _go.AddComponent<GameManager>();
            var calls = 0;
            EventBus.Subscribe<AppStateChanged>(_ => calls++);

            Assert.IsTrue(gm.SetState(AppState.Lab));
            Assert.IsFalse(gm.SetState(AppState.Lab));
            Assert.AreEqual(1, calls);
        }

        [Test]
        public void SetState_Sequence_MatchesSceneFlow()
        {
            var gm = _go.AddComponent<GameManager>();

            Assert.AreEqual(AppState.Boot, gm.State);
            Assert.IsTrue(gm.SetState(AppState.Lab));
            Assert.IsTrue(gm.SetState(AppState.ArteryWorld));
            Assert.IsTrue(gm.SetState(AppState.ChallengeRoom));
            Assert.IsTrue(gm.SetState(AppState.Report));
            Assert.AreEqual(AppState.Report, gm.State);
        }
    }
}
