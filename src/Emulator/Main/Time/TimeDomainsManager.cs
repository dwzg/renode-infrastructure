//
// Copyright (c) 2010-2026 Antmicro
//
// This file is licensed under the MIT License.
// Full license text is available in 'licenses/MIT.txt'.
//
using System;
using System.Collections.Concurrent;
using System.Threading;

using Antmicro.Renode.Utilities;

namespace Antmicro.Renode.Time
{
    /// <summary>
    /// Represents a helper class used to obtain a virtual time stamp of a current thread.
    /// </summary>
    public class TimeDomainsManager
    {
        public static TimeDomainsManager Instance = new TimeDomainsManager();

        /// <summary>
        /// Tries to obtain virtual time stamp for the current thread.
        /// </summary>
        /// <returns><c>true</c>, if virtual time stamp was obtained, <c>false</c> otherwise.</returns>
        /// <param name="virtualTimeStamp">Virtual time stamp.</param>
        public bool TryGetVirtualTimeStamp(out TimeStamp virtualTimeStamp)
        {
            if(currentThreadOverride != null)
            {
                virtualTimeStamp = currentThreadOverride();
                return true;
            }
            if(!timeGetters.TryGetValue(Thread.CurrentThread.ManagedThreadId, out var timestampGenerator))
            {
                virtualTimeStamp = default(TimeStamp);
                return false;
            }
            virtualTimeStamp = timestampGenerator();
            return true;
        }

        /// <summary>
        /// Registers a time stamp provider for the current thread.
        /// </summary>
        public IDisposable RegisterCurrentThread(Func<TimeStamp> f)
        {
            timeGetters.AddOrUpdate(Thread.CurrentThread.ManagedThreadId, f, (k, v) => f);
            return new DisposableWrapper().RegisterDisposeAction(() => Instance.UnregisterCurrentThread());
        }

        /// <summary>
        /// Temporarily overrides the time stamp provider of the current thread, until the returned scope is disposed.
        /// </summary>
        /// <remarks>
        /// Used when a thread executes code on behalf of another time sink, e.g., a CPU executed on the time source thread.
        /// Overrides can be nested. The scope is a struct, so overriding does not allocate.
        /// </remarks>
        public OverrideScope OverrideCurrentThread(Func<TimeStamp> f)
        {
            var previous = currentThreadOverride;
            currentThreadOverride = f;
            return new OverrideScope(previous);
        }

        /// <summary>
        /// Unregisters a time stamp provider for the current thread.
        /// </summary>
        public void UnregisterCurrentThread()
        {
            var result = timeGetters.TryRemove(Thread.CurrentThread.ManagedThreadId, out var unused);
            Renode.Debugging.DebugHelper.Assert(result, "Tried to unregister an unregistered thread.");
        }

        /// <summary>
        /// Returns virtual time stamp for the current thread.
        /// </summary>
        public TimeStamp VirtualTimeStamp
        {
            get
            {
                if(currentThreadOverride != null)
                {
                    return currentThreadOverride();
                }
                if(!timeGetters.TryGetValue(Thread.CurrentThread.ManagedThreadId, out var timestampGenerator))
                {
                    throw new ArgumentException($"Tried to obtain a virtual time stamp of an unregistered thread: '{Thread.CurrentThread.Name}'/{Thread.CurrentThread.ManagedThreadId}");
                }
                return timestampGenerator();
            }
        }

        private TimeDomainsManager()
        {
            timeGetters = new ConcurrentDictionary<int, Func<TimeStamp>>();
        }

        private readonly ConcurrentDictionary<int, Func<TimeStamp>> timeGetters;

        [ThreadStatic]
        private static Func<TimeStamp> currentThreadOverride;

        public readonly struct OverrideScope : IDisposable
        {
            public OverrideScope(Func<TimeStamp> previous)
            {
                this.previous = previous;
            }

            public void Dispose()
            {
                currentThreadOverride = previous;
            }

            private readonly Func<TimeStamp> previous;
        }
    }
}