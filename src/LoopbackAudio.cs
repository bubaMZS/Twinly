using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;

namespace Twinly
{
    /// <summary>
    /// Records what one process plays (Windows 10 2004+ "process loopback"), or, if that isn't available,
    /// everything the PC plays. Writes a 48 kHz / 16-bit / stereo WAV, padded with silence so it keeps time with the video.
    /// </summary>
    sealed class LoopbackAudio
    {
        const int Rate = 48000, Channels = 2, Bytes = 2, Block = Channels * Bytes;
        readonly int pid;
        readonly string path;
        Thread thread;
        volatile bool stop;
        public bool ProcessOnly { get; private set; }
        public string Error { get; private set; } = "";

        public LoopbackAudio(int pid, string path) { this.pid = pid; this.path = path; }

        public void Start()
        {
            thread = new Thread(Run) { IsBackground = true, Name = "Twinly audio capture" };
            thread.SetApartmentState(ApartmentState.MTA);
            thread.Start();
        }

        public void Stop()
        {
            stop = true;
            try { thread?.Join(5000); } catch { }
        }

        void Run()
        {
            IAudioClient client = null;
            IntPtr fmt = IntPtr.Zero;
            var evt = new AutoResetEvent(false);
            try
            {
                fmt = Marshal.AllocHGlobal(18);
                Marshal.WriteInt16(fmt, 0, 1); Marshal.WriteInt16(fmt, 2, Channels); Marshal.WriteInt32(fmt, 4, Rate);
                Marshal.WriteInt32(fmt, 8, Rate * Block); Marshal.WriteInt16(fmt, 12, Block); Marshal.WriteInt16(fmt, 14, Bytes * 8); Marshal.WriteInt16(fmt, 16, 0);
                const int LOOPBACK = 0x00020000, EVENTS = 0x00040000, AUTOCONVERT = unchecked((int)0x80000000), SRC_QUALITY = 0x08000000;

                client = ActivateProcessLoopback(pid);
                if (client != null && client.Initialize(0, LOOPBACK | EVENTS | AUTOCONVERT | SRC_QUALITY, 2000000, 0, fmt, IntPtr.Zero) == 0) ProcessOnly = true;
                else
                {
                    if (client != null) { Marshal.ReleaseComObject(client); client = null; }
                    client = ActivateDefaultOutput();
                    if (client == null || client.Initialize(0, LOOPBACK | EVENTS | AUTOCONVERT | SRC_QUALITY, 2000000, 0, fmt, IntPtr.Zero) != 0)
                        throw new InvalidOperationException("no loopback audio device");
                }
                client.SetEventHandle(evt.SafeWaitHandle.DangerousGetHandle());
                var iid = typeof(IAudioCaptureClient).GUID;
                if (client.GetService(ref iid, out object svc) != 0) throw new InvalidOperationException("no capture service");
                var cap = (IAudioCaptureClient)svc;

                using (var fs = new FileStream(path, FileMode.Create, FileAccess.Write))
                using (var w = new BinaryWriter(fs))
                {
                    WriteHeader(w, 0);
                    long frames = 0;
                    var buf = new byte[Rate * Block];
                    var zero = new byte[Rate * Block / 10];
                    var clock = System.Diagnostics.Stopwatch.StartNew();
                    client.Start();
                    while (!stop)
                    {
                        evt.WaitOne(20);
                        while (cap.GetNextPacketSize(out uint packet) == 0 && packet > 0)
                        {
                            if (cap.GetBuffer(out IntPtr data, out uint n, out uint flags, out ulong _, out ulong _) != 0) break;
                            int len = (int)n * Block;
                            if (len > buf.Length) buf = new byte[len];
                            if ((flags & 2) != 0) Array.Clear(buf, 0, len); else Marshal.Copy(data, buf, 0, len);
                            w.Write(buf, 0, len); frames += n;
                            cap.ReleaseBuffer(n);
                        }
                        // no packets while nothing plays: fill the gap with silence so audio stays in step with the video
                        long expected = (long)(clock.Elapsed.TotalSeconds * Rate);
                        while (expected - frames > Rate / 10)
                        {
                            w.Write(zero); frames += zero.Length / Block;
                        }
                    }
                    try { client.Stop(); } catch { }
                    Marshal.ReleaseComObject(cap);
                    w.Flush();
                    fs.Seek(0, SeekOrigin.Begin);
                    WriteHeader(w, frames * Block);
                }
            }
            catch (Exception ex) { Error = ex.Message; Log.Write("audio capture", ex); }
            finally
            {
                if (client != null) Marshal.ReleaseComObject(client);
                if (fmt != IntPtr.Zero) Marshal.FreeHGlobal(fmt);
                evt.Dispose();
            }
        }

        static void WriteHeader(BinaryWriter w, long dataBytes)
        {
            uint d = (uint)Math.Min(uint.MaxValue - 36, dataBytes);
            w.Write(new[] { (byte)'R', (byte)'I', (byte)'F', (byte)'F' }); w.Write(36 + d);
            w.Write(new[] { (byte)'W', (byte)'A', (byte)'V', (byte)'E', (byte)'f', (byte)'m', (byte)'t', (byte)' ' });
            w.Write(16); w.Write((short)1); w.Write((short)Channels); w.Write(Rate); w.Write(Rate * Block); w.Write((short)Block); w.Write((short)(Bytes * 8));
            w.Write(new[] { (byte)'d', (byte)'a', (byte)'t', (byte)'a' }); w.Write(d);
        }

        // ---------- activation ----------

        static IAudioClient ActivateProcessLoopback(int pid)
        {
            if (pid <= 0) return null;
            IntPtr pv = IntPtr.Zero, prm = IntPtr.Zero;
            try
            {
                prm = Marshal.AllocHGlobal(12);
                Marshal.WriteInt32(prm, 0, 1);      // AUDIOCLIENT_ACTIVATION_TYPE_PROCESS_LOOPBACK
                Marshal.WriteInt32(prm, 4, pid);
                Marshal.WriteInt32(prm, 8, 0);      // PROCESS_LOOPBACK_MODE_INCLUDE_TARGET_PROCESS_TREE
                pv = Marshal.AllocHGlobal(24);
                for (int i = 0; i < 24; i += 4) Marshal.WriteInt32(pv, i, 0);
                Marshal.WriteInt16(pv, 0, 65);      // VT_BLOB
                Marshal.WriteInt32(pv, 8, 12);
                Marshal.WriteIntPtr(pv, 16, prm);
                var h = new Done();
                var iid = typeof(IAudioClient).GUID;
                if (ActivateAudioInterfaceAsync("VAD\\Process_Loopback", ref iid, pv, h, out var op) != 0) return null;
                if (!h.Signal.WaitOne(5000)) return null;
                op.GetActivateResult(out int hr, out object unk);
                return hr == 0 ? unk as IAudioClient : null;
            }
            catch (Exception ex) { Log.Write("process loopback unavailable", ex); return null; }
            finally
            {
                if (pv != IntPtr.Zero) Marshal.FreeHGlobal(pv);
                if (prm != IntPtr.Zero) Marshal.FreeHGlobal(prm);
            }
        }

        static IAudioClient ActivateDefaultOutput()
        {
            try
            {
                var en = (IMMDeviceEnumerator)new MMDeviceEnumerator();
                if (en.GetDefaultAudioEndpoint(0, 0, out var dev) != 0) return null;
                var iid = typeof(IAudioClient).GUID;
                return dev.Activate(ref iid, 23, IntPtr.Zero, out object o) == 0 ? o as IAudioClient : null;
            }
            catch (Exception ex) { Log.Write("default output", ex); return null; }
        }

        [DllImport("Mmdevapi.dll", ExactSpelling = true)]
        static extern int ActivateAudioInterfaceAsync([MarshalAs(UnmanagedType.LPWStr)] string path, ref Guid riid, IntPtr prm,
            IActivateAudioInterfaceCompletionHandler handler, out IActivateAudioInterfaceAsyncOperation op);

        [ComVisible(true), ClassInterface(ClassInterfaceType.None)]
        class Done : IActivateAudioInterfaceCompletionHandler, IAgileObject
        {
            public readonly ManualResetEvent Signal = new ManualResetEvent(false);
            public void ActivateCompleted(IActivateAudioInterfaceAsyncOperation op) => Signal.Set();
        }

        [ComImport, Guid("94ea2b94-e9cc-49e0-c0ff-ee64ca8f5b90"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IAgileObject { }

        [ComImport, Guid("41D949AB-9862-444A-80F6-C261334DA5EB"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IActivateAudioInterfaceCompletionHandler
        {
            void ActivateCompleted(IActivateAudioInterfaceAsyncOperation op);
        }

        [ComImport, Guid("72A22D78-CDE4-431D-B8CC-843A71199B6D"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IActivateAudioInterfaceAsyncOperation
        {
            void GetActivateResult(out int hr, [MarshalAs(UnmanagedType.IUnknown)] out object iface);
        }

        [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")] class MMDeviceEnumerator { }

        [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IMMDeviceEnumerator
        {
            [PreserveSig] int EnumAudioEndpoints(int dataFlow, int stateMask, out IntPtr devices);
            [PreserveSig] int GetDefaultAudioEndpoint(int dataFlow, int role, out IMMDevice device);
        }

        [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IMMDevice
        {
            [PreserveSig] int Activate(ref Guid iid, int clsCtx, IntPtr activationParams, [MarshalAs(UnmanagedType.IUnknown)] out object iface);
        }

        [ComImport, Guid("1CB9AD4C-DBFA-4c32-B178-C2F568A703B2"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IAudioClient
        {
            [PreserveSig] int Initialize(int shareMode, int streamFlags, long bufferDuration, long periodicity, IntPtr format, IntPtr sessionGuid);
            [PreserveSig] int GetBufferSize(out uint frames);
            [PreserveSig] int GetStreamLatency(out long latency);
            [PreserveSig] int GetCurrentPadding(out uint padding);
            [PreserveSig] int IsFormatSupported(int shareMode, IntPtr format, out IntPtr closest);
            [PreserveSig] int GetMixFormat(out IntPtr format);
            [PreserveSig] int GetDevicePeriod(out long def, out long min);
            [PreserveSig] int Start();
            [PreserveSig] int Stop();
            [PreserveSig] int Reset();
            [PreserveSig] int SetEventHandle(IntPtr handle);
            [PreserveSig] int GetService(ref Guid iid, [MarshalAs(UnmanagedType.IUnknown)] out object service);
        }

        [ComImport, Guid("C8ADBD64-E71E-48a0-A4DE-185C395CD317"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IAudioCaptureClient
        {
            [PreserveSig] int GetBuffer(out IntPtr data, out uint frames, out uint flags, out ulong devicePosition, out ulong qpcPosition);
            [PreserveSig] int ReleaseBuffer(uint frames);
            [PreserveSig] int GetNextPacketSize(out uint frames);
        }
    }
}
