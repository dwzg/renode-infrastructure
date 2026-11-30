//
// Copyright (c) 2010-2026 Antmicro
//
// This file is licensed under the MIT License.
// Full license text is available in 'licenses/MIT.txt'.
//

using System;

using Antmicro.Renode.Debugging;

namespace Antmicro.Renode.Utilities
{
    public class SealableValue<T> where T : struct
    {
        /// <summary>
        /// Prevents changes of <see cref="Value"/> until the returned object is disposed; values set in the meantime are applied then.
        /// </summary>
        /// <remarks>
        /// The returned object is a struct, so sealing does not allocate (it is done, e.g., in every execution round of a CPU).
        /// Dispose it exactly once, e.g., with a <c>using</c> statement.
        /// </remarks>
        public SealScope Seal()
        {
            lock(locker)
            {
                lockCounter++;
                return new SealScope(this);
            }
        }

        public T Value
        {
            get => innerValue;
            set
            {
                lock(locker)
                {
                    deferredValue = value;
                    if(IsLocked)
                    {
                        return;
                    }
                    innerValue = value;
                }
            }
        }

        private void Unseal()
        {
            // This function should be only used by SealScope.Dispose()
            lock(locker)
            {
                DebugHelper.Assert(IsLocked);
                lockCounter--;

                if(!IsLocked)
                {
                    innerValue = deferredValue;
                }
            }
        }

        private bool IsLocked => lockCounter > 0;

        public readonly struct SealScope : IDisposable
        {
            public SealScope(SealableValue<T> owner)
            {
                this.owner = owner;
            }

            public void Dispose()
            {
                owner?.Unseal();
            }

            private readonly SealableValue<T> owner;
        }

        private T innerValue;
        private T deferredValue;

        private uint lockCounter;
        private readonly object locker = new object();
    }
}