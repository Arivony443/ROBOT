using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Text;

namespace RoboMate.Service
{
    // Lightweight wrapper around a Stockfish process. Reads stdout/stderr asynchronously
    // and exposes methods to send commands. Designed to avoid mixing sync/async reads.
    public class StockfishService : IDisposable
    {
        private Process? _process;
        private StreamWriter? _input;
        private StreamReader? _output;
        private StreamReader? _error;
        private CancellationTokenSource? _cts;
        private readonly object _writeLock = new();

        public event Action<string>? DataReceived;
        public event Action<string>? ErrorReceived;

        // Backward-compatible synchronous start (wraps async). Prefer StartAsync in new code.
        public void Start(string pathToExe)
        {
            StartAsync(pathToExe).GetAwaiter().GetResult();
        }

        public async Task StartAsync(string pathToExe, CancellationToken cancellation = default)
        {
            if (_process != null) throw new InvalidOperationException("Stockfish already started");

            _cts = CancellationTokenSource.CreateLinkedTokenSource(cancellation);

            _process = new Process();
            _process.StartInfo.FileName = pathToExe;
            _process.StartInfo.UseShellExecute = false;
            _process.StartInfo.RedirectStandardInput = true;
            _process.StartInfo.RedirectStandardOutput = true;
            _process.StartInfo.RedirectStandardError = true;
            _process.StartInfo.CreateNoWindow = true;
            _process.EnableRaisingEvents = true;

            if (!_process.Start()) throw new InvalidOperationException("Failed to start Stockfish process");

            _input = _process.StandardInput;
            _output = _process.StandardOutput;
            _error = _process.StandardError;

            var token = _cts.Token;

            // Read stdout
            _ = Task.Run(async () => await ReadLoopAsync(_output!, DataReceived, token).ConfigureAwait(false), token);
            // Read stderr
            _ = Task.Run(async () => await ReadLoopAsync(_error!, ErrorReceived, token).ConfigureAwait(false), token);

            // Initialize UCI and wait briefly for uciok (non-essential)
            await SendAsync("uci").ConfigureAwait(false);
            try
            {
                await WaitForResponseAsync("uciok", TimeSpan.FromSeconds(2)).ConfigureAwait(false);
            }
            catch { /* timeout ok */ }
        }

        private async Task ReadLoopAsync(StreamReader reader, Action<string>? handler, CancellationToken token)
        {
            try
            {
                while (!token.IsCancellationRequested)
                {
                    var line = await reader.ReadLineAsync().ConfigureAwait(false);
                    if (line == null) break;
                    try { handler?.Invoke(line); } catch { }
                }
            }
            catch (OperationCanceledException) { }
            catch { /* ignore */ }
        }

        public Task SendAsync(string command)
        {
            if (_input == null) throw new InvalidOperationException("Stockfish is not started");
            lock (_writeLock)
            {
                // use synchronous WriteLine to ensure order; StreamWriter is buffered and fast.
                try
                {
                    _input.WriteLine(command);
                    _input.Flush();
                }
                catch (Exception)
                {
                    // process closing
                }
            }
            return Task.CompletedTask;
        }

        public void Send(string command) => SendAsync(command).GetAwaiter().GetResult();

        // Wait for a specific response line contained in output (case-insensitive substring match)
        public Task WaitForResponseAsync(string substring, TimeSpan timeout)
        {
            var tcs = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);
            void Handler(string line)
            {
                if (line != null && line.IndexOf(substring, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    tcs.TrySetResult(0);
                }
            }

            DataReceived += Handler;
            var ct = new CancellationTokenSource(timeout);
            ct.Token.Register(() => tcs.TrySetCanceled(), useSynchronizationContext: false);

            return tcs.Task.ContinueWith(t =>
            {
                DataReceived -= Handler;
                return t;
            }).Unwrap();
        }

        public void Stop()
        {
            if (_process == null) return;
            try
            {
                Send("quit");
            }
            catch { }

            try
            {
                _cts?.Cancel();
                if (!_process.WaitForExit(500))
                {
                    _process.Kill(true);
                }
            }
            catch { }
            finally
            {
                try { _process.Dispose(); } catch { }
                _process = null;
                _input = null;
                _output = null;
                _error = null;
            }
        }

        public void Dispose()
        {
            Stop();
            _cts?.Dispose();
            _cts = null;
        }
    }
}
