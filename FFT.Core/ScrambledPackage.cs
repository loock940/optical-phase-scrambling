using System;
using System.IO;

namespace FFT.Core
{
    public static class ScrambledPackage
    {
        private const uint Magic = 0x46465453;
        private const int Version = 1;

        public static void Save(string path, int rows, int cols, double[] scrambledImage)
        {
            using (FileStream fs = new FileStream(path, FileMode.Create, FileAccess.Write))
            using (BinaryWriter bw = new BinaryWriter(fs))
            {
                bw.Write(Magic);
                bw.Write(Version);
                bw.Write(rows);
                bw.Write(cols);
                int total = rows * cols;
                for (int i = 0; i < total; i++)
                {
                    bw.Write(scrambledImage[i]);
                }
            }
        }

        public static void Load(string path, int expectedRows, int expectedCols, double[] destination)
        {
            using (FileStream fs = new FileStream(path, FileMode.Open, FileAccess.Read))
            using (BinaryReader br = new BinaryReader(fs))
            {
                uint magic = br.ReadUInt32();
                if (magic != Magic)
                {
                    throw new InvalidDataException("Arquivo não é um pacote .fft válido (magic mismatch).");
                }
                int version = br.ReadInt32();
                if (version != Version)
                {
                    throw new InvalidDataException("Versão de pacote não suportada: " + version);
                }
                int rows = br.ReadInt32();
                int cols = br.ReadInt32();
                if (rows != expectedRows || cols != expectedCols)
                {
                    throw new InvalidDataException(
                        "Dimensões incompatíveis. Pacote: " + rows + "x" + cols +
                        " · Esperado: " + expectedRows + "x" + expectedCols);
                }
                int total = rows * cols;
                for (int i = 0; i < total; i++)
                {
                    destination[i] = br.ReadDouble();
                }
            }
        }
    }
}
