// #define task1
// #define task2
#define task3
// #define extra1
// #define extra2

using System.Diagnostics;

namespace AsyncAndMultithreading2
{
    class Program
    {
        // int counter = 0;

        //     Thread[] threads = new Thread[20];
        //     for (int i = 0; i < 20; i++)
        //     {
        //         threads[i] = new Thread(() =>
        //         {
        //             for (int j = 0; j < 1000; j++)
        //                 counter++;  // НЕ АТОМАРНО: читать + увеличить + записать
        //         });
        //         threads[i].Start();
        //     }
        //     foreach (var t in threads) t.Join();

        //     // Ожидаем 10000, но получим меньше — данные потерялись!
        //     Console.WriteLine($"Итог: {counter}");

        #if task1

        static int counter = 0;

        static void RiseCounter()
        {
            for(int i = 0; i < 10000; i++)
            {
                // counter++;
                // Interlocked.Add(ref counter, 1);
                Interlocked.Increment(ref counter);
                
            }
        }

        static int AmountOfTests = 10;

        #endif

        #if task2

        static double[] RefList = new double[10000000];
        static double[] SlowList = new double[RefList.Length];
        static double[] ParallelList = new double[RefList.Length];

        static double Logic(double val)
        {
            return Math.Sqrt(Math.Sin(val) * Math.Cos(val));
        }
        
        static void ParallelLogic(int i)
        {
            ParallelList[i] = Logic(RefList[i]);
        }

        #endif

        #if task3

        static async Task<byte[]> DownloadAsync(int id, IProgress<int> progress, CancellationToken ct)
        {
            var result = new List<byte>(101);
            for (byte i = 0; i <= 100; i++)
            {
                await Task.Delay(50, ct);
                progress.Report(i);
                result.Add(i);
            }
            return result.ToArray();
        }

        #endif
        static async Task Main(string[] args)
        {
            #if task1

            for (int am = 0; am < AmountOfTests; am++)
            {
                counter = 0;
                Thread[] threads = new Thread[5];
                
                for (int i = 0; i < threads.Length; i++)
                {
                    threads[i] = new Thread(RiseCounter);
                    threads[i].Start();
                }
                foreach (var t in threads) t.Join();

                Console.WriteLine($"Итог: {counter}");
            }

            #endif

            #if task2

            var ran = new Random();

            for (int i = 0; i < RefList.Length; i++)
            {
                RefList[i] = (double)ran.Next() / 10000.0;
            }

            var slowStopWatch = Stopwatch.StartNew();
            for (int i = 0; i < SlowList.Length; i++)
            {
                SlowList[i] = Logic(RefList[i]);
            }
            slowStopWatch.Stop();

            var parallelStopWatch = Stopwatch.StartNew();
            Parallel.For(0, ParallelList.Length, ParallelLogic);
            parallelStopWatch.Stop();

            if (!Enumerable.SequenceEqual(SlowList, ParallelList))
            {
                throw new Exception("Неожиданная ошибка: списки не равны!");
            }
            
            int slowTime = (int)slowStopWatch.ElapsedMilliseconds;
            int parallelTime = (int)parallelStopWatch.ElapsedMilliseconds;
            Console.WriteLine($"{slowTime} - время выполнения последовательного");
            Console.WriteLine($"{parallelTime} - время выполнения многопоточно");
            Console.WriteLine($"{slowTime}/{parallelTime} = {(float)slowTime/parallelTime} - во сколько раз это выгоднее?");
            
            #if extra1
            
            var dependency = new Dictionary<int, int>();

            var opts = new ParallelOptions();
            for(int i = 1; i <= 8; i *= 2) // 1, 2, 4, 8
            {
                opts = new ParallelOptions { MaxDegreeOfParallelism = i };
                parallelStopWatch = Stopwatch.StartNew();
                Parallel.For(0, ParallelList.Length, opts, ParallelLogic);
                parallelStopWatch.Stop();

                if (!Enumerable.SequenceEqual(SlowList, ParallelList))
                {
                    throw new Exception($"Неожиданная ошибка: списки не равны!(Использовалось {i} потоков)");
                }

                dependency.Add(opts.MaxDegreeOfParallelism, (int)parallelStopWatch.ElapsedMilliseconds);
            }

            opts = new ParallelOptions { MaxDegreeOfParallelism = Environment.ProcessorCount };
            parallelStopWatch = Stopwatch.StartNew();
            Parallel.For(0, ParallelList.Length, opts, ParallelLogic);
            parallelStopWatch.Stop();

            dependency.Add(opts.MaxDegreeOfParallelism, (int)parallelStopWatch.ElapsedMilliseconds);

            Console.WriteLine("1 - сколько потоков использовалось, 2 - время выполнения(мсек)");
            foreach(var i in dependency)
            {
                Console.WriteLine(i);
            }
            #endif
            #endif

            #if task3

            var ct = new CancellationToken();

            var test = new CancellationTokenSource();
            test.CancelAfter(2000);
            
            var tasks = new List<Task<byte[]>>();

            for (byte i = 0; i < 2; i++){
                int id = i; // Без этого у всех процессов будет id = максимальному
                Task<byte[]> t = DownloadAsync(
                    0,
                    new Progress<int>(progress => Console.WriteLine($"[{id}]: {progress}%")),
                    ct
                );
                tasks.Add(t);
            }

            byte[][] result = await Task.WhenAll(tasks);

            #endif
        }
    }
}