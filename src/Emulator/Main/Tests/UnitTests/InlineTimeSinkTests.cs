//
// Copyright (c) 2010-2026 Antmicro
//
// This file is licensed under the MIT License.
// Full license text is available in 'licenses/MIT.txt'.
//
using System;
using System.Threading;

using Antmicro.Renode.Time;

using NUnit.Framework;

namespace UnitTests
{
    [TestFixture]
    public class InlineTimeSinkTests
    {
        [Test]
        public void ShouldExecuteSinksOnTimeSourceThreadInSerialExecution()
        {
            const int roundsCount = 20;
            using(var masterTimeSource = new MasterTimeSource { ExecuteInSerial = true, ExecuteSinksOnTimeSourceThread = true })
            {
                var sinks = new[] { new InlineTimeSink(), new InlineTimeSink() };
                foreach(var sink in sinks)
                {
                    masterTimeSource.RegisterSink(sink);
                }

                // the first round does not increment the time - it just triggers a sync point
                masterTimeSource.Run(roundsCount + 1);

                foreach(var sink in sinks)
                {
                    Assert.AreEqual(roundsCount * masterTimeSource.Quantum.Ticks, sink.ElapsedVirtualTime.Ticks);
                    Assert.AreEqual(roundsCount, sink.InlineRounds + sink.ThreadRounds);
                    // a grant is executed by the sink's thread only if it is not waiting for a grant yet, e.g., right after starting
                    Assert.GreaterOrEqual(sink.InlineRounds, roundsCount - 2);
                    Assert.AreEqual(Environment.CurrentManagedThreadId, sink.InlineThreadId);
                }
            }
        }

        [Test]
        public void ShouldNotExecuteManySinksOnTimeSourceThreadInParallelExecution()
        {
            const int roundsCount = 5;
            using(var masterTimeSource = new MasterTimeSource { ExecuteInSerial = false, ExecuteSinksOnTimeSourceThread = true })
            {
                var sinks = new[] { new InlineTimeSink(), new InlineTimeSink() };
                foreach(var sink in sinks)
                {
                    masterTimeSource.RegisterSink(sink);
                }

                masterTimeSource.Run(roundsCount + 1);

                foreach(var sink in sinks)
                {
                    Assert.AreEqual(roundsCount * masterTimeSource.Quantum.Ticks, sink.ElapsedVirtualTime.Ticks);
                    Assert.AreEqual(0, sink.InlineRounds);
                    Assert.AreEqual(roundsCount, sink.ThreadRounds);
                }
            }
        }

        [Test]
        public void ShouldExecuteSingleSinkOnTimeSourceThreadInParallelExecution()
        {
            const int roundsCount = 20;
            using(var masterTimeSource = new MasterTimeSource { ExecuteInSerial = false, ExecuteSinksOnTimeSourceThread = true })
            {
                var sink = new InlineTimeSink();
                masterTimeSource.RegisterSink(sink);

                masterTimeSource.Run(roundsCount + 1);

                Assert.AreEqual(roundsCount * masterTimeSource.Quantum.Ticks, sink.ElapsedVirtualTime.Ticks);
                Assert.AreEqual(roundsCount, sink.InlineRounds + sink.ThreadRounds);
                Assert.GreaterOrEqual(sink.InlineRounds, roundsCount - 2);
            }
        }

        [Test]
        public void ShouldUseSinkThreadWhenSinkCannotExecuteInline()
        {
            const int roundsCount = 5;
            using(var masterTimeSource = new MasterTimeSource { ExecuteInSerial = true, ExecuteSinksOnTimeSourceThread = true })
            {
                var sink = new InlineTimeSink { CanExecuteInline = false };
                masterTimeSource.RegisterSink(sink);

                masterTimeSource.Run(roundsCount + 1);

                Assert.AreEqual(roundsCount * masterTimeSource.Quantum.Ticks, sink.ElapsedVirtualTime.Ticks);
                Assert.AreEqual(0, sink.InlineRounds);
                Assert.AreEqual(roundsCount, sink.ThreadRounds);
            }
        }

        [Test]
        public void ShouldLetSinkThreadFinishIntervalAfterBreakInInlineExecution()
        {
            const int roundsCount = 10;
            using(var masterTimeSource = new MasterTimeSource { ExecuteInSerial = true, ExecuteSinksOnTimeSourceThread = true })
            {
                // every inline execution uses only half of the interval and reports a break
                var sink = new InlineTimeSink { BreakInline = true };
                masterTimeSource.RegisterSink(sink);

                masterTimeSource.Run(roundsCount + 1);

                Assert.AreEqual(roundsCount * masterTimeSource.Quantum.Ticks, sink.ElapsedVirtualTime.Ticks);
                Assert.AreEqual(roundsCount + 1, masterTimeSource.NumberOfSyncPoints);
                Assert.Greater(sink.InlineRounds, 0);
                // the remaining half of each interval broken inline is executed by the sink's thread
                Assert.GreaterOrEqual(sink.ThreadRounds, sink.InlineRounds);
            }
        }

        private class InlineTimeSink : IInlineTimeSink
        {
            public void ExecuteInline(TimeInterval interval)
            {
                InlineThreadId = Environment.CurrentManagedThreadId;
                InlineRounds++;
                if(BreakInline)
                {
                    var half = TimeInterval.FromTicks(interval.Ticks / 2);
                    ElapsedVirtualTime += interval - half;
                    handle.ReportBackAndBreak(half);
                }
                else
                {
                    ElapsedVirtualTime += interval;
                    handle.ReportBackAndContinue(TimeInterval.Empty);
                }
            }

            public TimeHandle TimeHandle
            {
                get => handle;
                set
                {
                    handle = value;
                    dispatcherThread = new Thread(Dispatcher) { Name = "InlineTimeSink Dispatcher Thread", IsBackground = true };
                    dispatcherThread.Start();
                }
            }

            public bool CanExecuteInline { get; set; } = true;

            public bool IsIdle { get; set; }

            public bool BreakInline { get; set; }

            public TimeInterval ElapsedVirtualTime { get; private set; }

            public int InlineRounds { get; private set; }

            public int ThreadRounds { get; private set; }

            public int InlineThreadId { get; private set; }

            private void Dispatcher()
            {
                handle.SinkSideActive = true;
                while(!handle.DetachRequested)
                {
                    if(!handle.RequestTimeInterval(out var interval))
                    {
                        continue;
                    }
                    ThreadRounds++;
                    ElapsedVirtualTime += interval;
                    handle.ReportBackAndContinue(TimeInterval.Empty);
                }
                handle.SinkSideActive = false;
            }

            private Thread dispatcherThread;
            private TimeHandle handle;
        }
    }
}
