using System;
using System.Net;
using System.Net.Sockets;
using System.Text;
using UnityEngine;

namespace Depot
{
    // The high bit of the 2-byte length marks PCM. Never block a game frame
    // waiting for a slow listener. Keep partial writes, drop new voice first.
    internal sealed class LanPeer : IDisposable
    {
        const float Timeout = 14f;
        readonly TcpClient client;
        readonly Socket socket;
        readonly byte[] buffer;
        readonly byte[] outgoing = new byte[32768];
        const int VoiceSize = 5 + VoicePcm.Bytes;
        int used, queued;
        float voiceCredit = 10, creditAt;
        public float Seen;
        public float voice, voiceUntil;
        public bool ready;
        public LanPeer(TcpClient c, int limit)
        {
            client = c;
            c.NoDelay = true;
            socket = c.Client;
            socket.Blocking = false;
            buffer = new byte[limit + 2];
            Seen = Time.realtimeSinceStartup;
        }

        public bool Send(object item)
        {
            try
            {
                var json = JsonUtility.ToJson(item);
                int count = Encoding.UTF8.GetByteCount(json);
                if (queued + count + 2 > outgoing.Length) return false;
                outgoing[queued++] = (byte)(count >> 8);
                outgoing[queued++] = (byte)count;
                queued += Encoding.UTF8.GetBytes(json, 0, json.Length, outgoing, queued);
                return Flush();
            }
            catch (Exception) { return false; }
        }

        public void SendVoice(int round, int slot, byte[] pcm, int offset)
        {
            if (queued + VoiceSize + 2 > outgoing.Length / 2) return;
            outgoing[queued++] = (byte)(128 | (VoiceSize >> 8));
            outgoing[queued++] = (byte)(VoiceSize & 255);
            outgoing[queued++] = (byte)slot;
            for (int j = 0; j < 4; j++) outgoing[queued++] = (byte)(round >> (8 * j));
            Buffer.BlockCopy(pcm, offset, outgoing, queued, VoicePcm.Bytes);
            queued += VoicePcm.Bytes;
        }

        bool Flush()
        {
            if (queued == 0) return true;
            int n = socket.Send(outgoing, 0, queued, SocketFlags.None, out var error);
            if (error == SocketError.WouldBlock) return true;
            if (error != SocketError.Success || n <= 0) return false;
            queued -= n;
            if (queued != 0) Buffer.BlockCopy(outgoing, n, outgoing, 0, queued);
            return true;
        }

        public bool AcceptVoice(float now)
        {
            voiceCredit = Mathf.Min(10, voiceCredit + (now - creditAt) * 50);
            creditAt = now;
            if (voiceCredit < 1) return false;
            voiceCredit--;
            return true;
        }

        public bool Poll(Func<string, bool> parse, Func<int, int, byte[], int, bool> receive)
        {
            try
            {
                if (!Flush()) return false;
                for (int n = 0; n < 48; ++n)
                {
                    if (used >= 2)
                    {
                        bool pcm = (buffer[0] & 128) != 0;
                        int size = 256 * (buffer[0] & 127) + buffer[1];
                        if (size <= 0 || size > buffer.Length - 2 || (pcm && size != VoiceSize)) return false;
                        if (used >= size + 2)
                        {
                            if (pcm)
                            {
                                int round = buffer[3] | buffer[4] << 8 | buffer[5] << 16 | buffer[6] << 24;
                                if (!receive(round, buffer[2], buffer, 7)) return false;
                            }
                            else
                            {
                                if (!parse(Encoding.UTF8.GetString(buffer, 2, size))) return false;
                                Seen = Time.realtimeSinceStartup;
                            }
                            used -= size + 2;
                            Buffer.BlockCopy(buffer, size + 2, buffer, 0, used);
                            continue;
                        }
                    }
                    int read = socket.Receive(buffer, used, buffer.Length - used, SocketFlags.None, out var error);
                    if (error == SocketError.WouldBlock) break;
                    if (error != SocketError.Success || read <= 0) return false;
                    used += read;
                }
                return Time.realtimeSinceStartup - Seen < Timeout;
            }
            catch (Exception) { return false; }
        }

        public void Dispose() => client.Close();
    }

}
