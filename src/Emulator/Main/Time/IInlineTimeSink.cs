//
// Copyright (c) 2010-2026 Antmicro
//
// This file is licensed under the MIT License.
// Full license text is available in 'licenses/MIT.txt'.
//
namespace Antmicro.Renode.Time
{
    /// <summary>
    /// A time sink that can execute a granted time interval on the thread of its time source.
    /// </summary>
    /// <remarks>
    /// Such a sink still has its own thread following the usual <see cref="TimeHandle"/> protocol.
    /// See <see cref="TimeHandle.TryGrantTimeIntervalAndExecuteInline"/> and <see cref="TimeSourceBase.ExecuteSinksOnTimeSourceThread"/>.
    /// </remarks>
    public interface IInlineTimeSink : ITimeSink
    {
        /// <summary>
        /// Executes the granted time interval on the current thread, as the sink's own thread would after a successful
        /// <see cref="TimeHandle.RequestTimeInterval"/>, and reports back to the time handle.
        /// </summary>
        void ExecuteInline(TimeInterval interval);

        /// <summary>
        /// Gets the flag indicating if the sink is idle, i.e., if it would not execute anything in a time interval granted now,
        /// as long as no event (e.g., of a clock source) arrives. Valid only when <see cref="CanExecuteInline"/> is true
        /// and the sink's own thread is not executing.
        /// </summary>
        bool IsIdle { get; }

        /// <summary>
        /// Gets the flag indicating if <see cref="ExecuteInline"/> can be called now.
        /// When it turns false during <see cref="ExecuteInline"/>, the sink's own thread continues.
        /// </summary>
        bool CanExecuteInline { get; }
    }
}
