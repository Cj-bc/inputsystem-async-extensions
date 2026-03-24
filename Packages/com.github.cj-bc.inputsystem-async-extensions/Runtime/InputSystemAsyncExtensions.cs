using System;
using System.Threading;
using UnityEngine.InputSystem;
using Cysharp.Threading.Tasks;

namespace InputSystemAsyncExtensions
{
    public static class InputSystemAsyncExtensions
    {
        public static UniTask PerformedAsync(this InputAction action, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var ucs = new UniTaskCompletionSource();

            CancellationTokenRegistration registeration = default;

            Action<InputAction.CallbackContext> onPerformed = default;
            onPerformed = _ =>
            {
                action.performed -= onPerformed;
                registeration.Dispose();
                ucs.TrySetResult();
            };

            action.performed += onPerformed;

            if (cancellationToken.CanBeCanceled)
            {
                registeration = cancellationToken.RegisterWithoutCaptureExecutionContext(state =>
                {
                    var s = ((UniTaskCompletionSource ucs, CancellationToken token, InputAction action,
                                 Action<InputAction.CallbackContext> onPerformed))state;
                    s.ucs.TrySetCanceled(s.token);
                    s.action.performed -= s.onPerformed;
                }, (ucs, cancellationToken, action, onPerformed));
            }

            return ucs.Task;
        }
    }
}
