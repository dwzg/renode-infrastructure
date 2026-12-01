//
// Copyright (c) 2010-2026 Antmicro
//
// This file is licensed under the MIT License.
// Full license text is available in 'licenses/MIT.txt'.
//

using System.Linq;

using Antmicro.Renode.Core;
using Antmicro.Renode.Time;

namespace Antmicro.Renode.UserInterface
{
    // this class provides extension methods for monitor only!
    public static class MonitorTimeExtensions
    {
        public static void SetAdvanceImmediately(this Machine @this, bool val)
        {
            @this.LocalTimeSource.AdvanceImmediately = val;
        }

        public static void SetQuantum(this Machine @this, TimeInterval interval)
        {
            @this.LocalTimeSource.Quantum = interval;
        }

        public static string GetTimeSourceInfo(this Machine @this)
        {
            return @this.LocalTimeSource.ToString();
        }

        public static void SetAdvanceImmediately(this Emulation @this, bool val)
        {
            @this.MasterTimeSource.AdvanceImmediately = val;
        }

        public static void SetQuantum(this Emulation @this, TimeInterval interval)
        {
            @this.MasterTimeSource.Quantum = interval;
        }

        public static void SetGlobalQuantum(this Emulation @this, TimeInterval quantum)
        {
            SetQuantumRecursively(@this.MasterTimeSource, quantum);
        }

        public static void SetGlobalAdvanceImmediately(this Emulation @this, bool val)
        {
            SetAdvanceImmediatelyRecursively(@this.MasterTimeSource, val);
        }

        public static string GetTimeSourceInfo(this Emulation @this)
        {
            return @this.MasterTimeSource.ToString();
        }

        public static void SetGlobalSerialExecution(this Emulation @this, bool val)
        {
            SetSerialExecutionRecursively(@this.MasterTimeSource, val);
        }

        /// <summary>
        /// Makes the time sources execute CPUs on their own threads in serial execution (and a single CPU in any case),
        /// avoiding thread hand-offs in every quantum. This is the default; pass false to have every CPU executed by its own thread.
        /// See <see cref="TimeSourceBase.ExecuteSinksOnTimeSourceThread"/>.
        /// </summary>
        public static void SetGlobalSerialExecutionOnTimeSourceThread(this Emulation @this, bool val)
        {
            SetRecursively(@this.MasterTimeSource, source => source.ExecuteSinksOnTimeSourceThread = val);
        }

        /// <summary>
        /// Sets the maximum time interval granted at once when all CPUs wait for an interrupt and no timer event is due.
        /// Requires executing CPUs on the time source thread. See <see cref="TimeSourceBase.IdleQuantum"/>.
        /// </summary>
        public static void SetGlobalIdleQuantum(this Emulation @this, TimeInterval interval)
        {
            SetRecursively(@this.MasterTimeSource, source => source.IdleQuantum = interval);
        }

        public static bool SetSerialExecution(this Machine @this, bool val)
        {
            var previousValue = @this.LocalTimeSource.ExecuteInSerial;
            @this.LocalTimeSource.ExecuteInSerial = val;
            return previousValue;
        }

        private static void SetSerialExecutionRecursively(TimeSourceBase source, bool val)
        {
            source.ExecuteInSerial = val;
            foreach(var sink in source.Sinks.OfType<TimeSourceBase>())
            {
                SetSerialExecutionRecursively(sink, val);
            }
        }

        private static void SetRecursively(TimeSourceBase source, System.Action<TimeSourceBase> setter)
        {
            setter(source);
            foreach(var sink in source.Sinks.OfType<TimeSourceBase>())
            {
                SetRecursively(sink, setter);
            }
        }

        private static void SetAdvanceImmediatelyRecursively(TimeSourceBase source, bool val)
        {
            source.AdvanceImmediately = val;
            foreach(var sink in source.Sinks.OfType<TimeSourceBase>())
            {
                SetAdvanceImmediatelyRecursively(sink, val);
            }
        }

        private static void SetQuantumRecursively(TimeSourceBase source, TimeInterval quantum)
        {
            source.Quantum = quantum;
            foreach(var sink in source.Sinks.OfType<TimeSourceBase>())
            {
                SetQuantumRecursively(sink, quantum);
            }
        }
    }
}