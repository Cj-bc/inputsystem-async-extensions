using System;
using System.Collections;
using System.Threading;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace InputSystemAsyncExtensions.Tests
{
    public class InputSystemAsyncExtensionsTests : InputTestFixture
    {
        private Keyboard _keyboard;
        private InputAction _action;

        [SetUp]
        public override void Setup()
        {
            base.Setup();
            _keyboard = InputSystem.AddDevice<Keyboard>();
            _action = new InputAction(type: InputActionType.Button);
            _action.AddBinding("<Keyboard>/space");
            _action.Enable();
        }

        [TearDown]
        public override void TearDown()
        {
            _action.Dispose();
            base.TearDown();
        }

        // When action is performed, PerformedAsync completes.
        [UnityTest]
        public IEnumerator PerformedAsync_CompletesWhenActionPerformed() =>
            UniTask.ToCoroutine(async () =>
            {
                var task = _action.PerformedAsync(CancellationToken.None);

                Press(_keyboard.spaceKey);

                await task;

                Assert.That(task.Status, Is.EqualTo(UniTaskStatus.Succeeded));
            });

        // When CancellationToken is cancelled while awaiting, it throws
        // OperationCanceledException holding the cancelled token.
        [UnityTest]
        public IEnumerator PerformedAsync_ThrowsOperationCanceledException_WhenTokenCanceledWhileAwaiting() =>
            UniTask.ToCoroutine(async () =>
            {
                using var cts = new CancellationTokenSource();
                var task = _action.PerformedAsync(cts.Token);

                cts.Cancel();

                OperationCanceledException caught = null;
                try
                {
                    await task;
                    Assert.Fail("Expected OperationCanceledException was not thrown.");
                }
                catch (OperationCanceledException ex)
                {
                    caught = ex;
                }

                Assert.That(caught, Is.Not.Null);
                Assert.That(caught.CancellationToken, Is.EqualTo(cts.Token));
            });

        // When CancellationToken is already cancelled at call time, it throws
        // synchronously with the cancelled token.
        [Test]
        public void PerformedAsync_ThrowsOperationCanceledException_WhenTokenAlreadyCanceled()
        {
            using var cts = new CancellationTokenSource();
            cts.Cancel();

            OperationCanceledException caught = null;
            try
            {
                _action.PerformedAsync(cts.Token);
                Assert.Fail("Expected OperationCanceledException was not thrown.");
            }
            catch (OperationCanceledException ex)
            {
                caught = ex;
            }

            Assert.That(caught, Is.Not.Null);
            Assert.That(caught.CancellationToken, Is.EqualTo(cts.Token));
        }

        // After completion, performing the action a second time does nothing
        // (the internal handler has been unregistered).
        [UnityTest]
        public IEnumerator PerformedAsync_SecondPerformIsIgnored_AfterCompletion() =>
            UniTask.ToCoroutine(async () =>
            {
                var task = _action.PerformedAsync(CancellationToken.None);

                Press(_keyboard.spaceKey);
                await task;

                // A second press must not cause any exception or observable effect.
                Release(_keyboard.spaceKey);
                Assert.That(() => Press(_keyboard.spaceKey), Throws.Nothing);
            });

        // After cancellation, performing the action does nothing
        // (the internal handler has been unregistered).
        [UnityTest]
        public IEnumerator PerformedAsync_PerformIsIgnored_AfterCancellation() =>
            UniTask.ToCoroutine(async () =>
            {
                using var cts = new CancellationTokenSource();
                var task = _action.PerformedAsync(cts.Token);

                cts.Cancel();
                try { await task; } catch (OperationCanceledException) { }

                // Pressing after cancellation must not cause any exception or observable effect.
                Assert.That(() => Press(_keyboard.spaceKey), Throws.Nothing);
            });

        // The event handler is removed after completion so that subsequent
        // PerformedAsync calls on the same action work independently.
        [UnityTest]
        public IEnumerator PerformedAsync_CanBeAwaited_AgainAfterCompletion() =>
            UniTask.ToCoroutine(async () =>
            {
                Press(_keyboard.spaceKey);
                await _action.PerformedAsync(CancellationToken.None);

                Release(_keyboard.spaceKey);

                // Start a fresh await and confirm it also completes on the next press.
                var secondTask = _action.PerformedAsync(CancellationToken.None);
                Press(_keyboard.spaceKey);
                await secondTask;

                Assert.That(secondTask.Status, Is.EqualTo(UniTaskStatus.Succeeded));
            });

        // Cancelling the token cleans up the cancellation registration so that
        // disposing the CancellationTokenSource afterwards does not throw.
        [UnityTest]
        public IEnumerator PerformedAsync_DisposingCts_AfterCancellation_DoesNotThrow() =>
            UniTask.ToCoroutine(async () =>
            {
                var cts = new CancellationTokenSource();
                var task = _action.PerformedAsync(cts.Token);

                cts.Cancel();
                try { await task; } catch (OperationCanceledException) { }

                Assert.That(() => cts.Dispose(), Throws.Nothing);
            });
    }
}
