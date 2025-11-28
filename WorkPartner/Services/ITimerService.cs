using System;

namespace WorkPartner.Services
{
    public interface ITimerService
    {
        event Action<TimeSpan> Tick;
        void Start();
        void Stop();
    }
}