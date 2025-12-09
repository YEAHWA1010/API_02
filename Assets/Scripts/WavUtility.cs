using System;
using System.IO;
using System.Text;
using UnityEngine;

public static class WavUtility
{
    /// <summary>
    /// Unity AudioClip을 16-bit PCM WAV 바이트 배열로 변환
    /// </summary>
    public static byte[] AudioClipToWavBytes(AudioClip clip)
    {
        if (clip == null)
            throw new ArgumentNullException(nameof(clip));

        int samples = clip.samples * clip.channels;
        float[] data = new float[samples];
        clip.GetData(data, 0);

        // float[-1,1] -> 16bit PCM little-endian
        byte[] pcmBytes = new byte[samples * 2];
        int pcmIndex = 0;
        for (int i = 0; i < samples; ++i)
        {
            short value = (short)Mathf.Clamp(data[i] * 32767f, -32768f, 32767f);
            pcmBytes[pcmIndex++] = (byte)(value & 0xFF);
            pcmBytes[pcmIndex++] = (byte)((value >> 8) & 0xFF);
        }

        int sampleRate = clip.frequency;
        int channels = clip.channels;
        int byteRate = sampleRate * channels * 2;
        int subchunk2Size = pcmBytes.Length;
        int chunkSize = 36 + subchunk2Size;

        using (var memStream = new MemoryStream(44 + subchunk2Size))
        using (var writer = new BinaryWriter(memStream, Encoding.UTF8))
        {
            // RIFF 헤더
            writer.Write(Encoding.ASCII.GetBytes("RIFF"));
            writer.Write(chunkSize);
            writer.Write(Encoding.ASCII.GetBytes("WAVE"));

            // fmt 서브청크
            writer.Write(Encoding.ASCII.GetBytes("fmt "));
            writer.Write(16);                    // Subchunk1Size (16 for PCM)
            writer.Write((short)1);              // AudioFormat = 1 (PCM)
            writer.Write((short)channels);       // NumChannels
            writer.Write(sampleRate);            // SampleRate
            writer.Write(byteRate);              // ByteRate
            writer.Write((short)(channels * 2)); // BlockAlign
            writer.Write((short)16);             // BitsPerSample

            // data 서브청크
            writer.Write(Encoding.ASCII.GetBytes("data"));
            writer.Write(subchunk2Size);
            writer.Write(pcmBytes);

            return memStream.ToArray();
        }
    }
}
