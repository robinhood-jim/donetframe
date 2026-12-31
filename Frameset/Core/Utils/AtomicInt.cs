using System.Threading;

namespace Frameset.Core.Utils
{
    public class AtomicInt
    {
        private static int _value;
        public AtomicInt() : this(0)
        {

        }
        public AtomicInt(int startVal)
        {
            _value = startVal;
        }
        public int Get()
        {
            return _value;
        }
        public void Set(int value)
        {
            Interlocked.Exchange(ref _value, value);
        }
        public int GetAndAdd(int delta)
        {
            for (; ; )
            {
                int current = Get();
                int next = current + delta;
                if (CompareAndSet(current, next))
                {
                    return current;
                }
            }
        }
        public bool CompareAndSet(int expected, int result)
        {
            return Interlocked.CompareExchange(ref _value, result, expected) == expected;
        }

        public int Increment()
        {
            return GetAndAdd(1);
        }
        public int Decrement()
        {
            return GetAndAdd(-1);
        }
        public static implicit operator int(AtomicInt value)
        {
            return value.Get();
        }
    }
}
