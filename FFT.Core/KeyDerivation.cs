using System;
using System.Text;

namespace FFT.Core
{
    public sealed class KeyDerivation
    {
        private const ulong FnvOffsetBasis = 14695981039346656037UL;
        private const ulong FnvPrime = 1099511628211UL;

        private const ulong LcgMultiplier = 6364136223846793005UL;
        private const ulong LcgIncrement = 1442695040888963407UL;

        private readonly int _rows;
        private readonly int _cols;
        private readonly int _totalCells;
        private readonly byte[] _utf8Buffer;
        private readonly int _utf8BufferCapacity;
        private readonly double[] _scratchPhase;
        private readonly Encoding _utf8;

        public KeyDerivation(int rows, int cols, int maxPasswordBytes)
        {
            _rows = rows;
            _cols = cols;
            _totalCells = rows * cols;
            _utf8BufferCapacity = maxPasswordBytes;
            _utf8Buffer = new byte[maxPasswordBytes];
            _scratchPhase = new double[_totalCells];
            _utf8 = Encoding.UTF8;
        }

        public ulong HashFnv1a(byte[] data, int length)
        {
            ulong hash = FnvOffsetBasis;
            for (int i = 0; i < length; i++)
            {
                hash ^= data[i];
                hash *= FnvPrime;
            }
            return hash;
        }

        public int EncodePasswordUtf8(string password)
        {
            int byteCount = _utf8.GetByteCount(password);
            if (byteCount > _utf8BufferCapacity)
            {
                byteCount = _utf8BufferCapacity;
            }
            _utf8.GetBytes(password, 0, password.Length, _utf8Buffer, 0);
            return byteCount;
        }

        public void DeriveFromPassword(string password, double[] phaseMatrix)
        {
            int byteCount = EncodePasswordUtf8(password);
            ulong seed = HashFnv1a(_utf8Buffer, byteCount);
            FillLcg(seed, phaseMatrix);
            ApplyHermitianSymmetry2D(phaseMatrix);
        }

        public void DeriveFromKeyFile(byte[] keyBytes, int length, double[] phaseMatrix)
        {
            for (int i = 0; i < _totalCells; i++)
            {
                int baseIndex = (i * 8) % length;
                ulong block = 0UL;
                for (int b = 0; b < 8; b++)
                {
                    int idx = (baseIndex + b) % length;
                    block |= ((ulong)keyBytes[idx]) << (b * 8);
                }
                phaseMatrix[i] = BlockToPhase(block);
            }
            ApplyHermitianSymmetry2D(phaseMatrix);
        }

        private void FillLcg(ulong seed, double[] phaseMatrix)
        {
            ulong state = seed;
            for (int i = 0; i < _totalCells; i++)
            {
                state = (state * LcgMultiplier) + LcgIncrement;
                phaseMatrix[i] = BlockToPhase(state);
            }
        }

        private static double BlockToPhase(ulong block)
        {
            double normalized = (block >> 11) * (1.0 / 9007199254740992.0);
            return (normalized * (2.0 * Math.PI)) - Math.PI;
        }

        private void ApplyHermitianSymmetry2D(double[] phaseMatrix)
        {
            int halfRows = _rows / 2;
            for (int u = 0; u <= halfRows; u++)
            {
                int uMirror = (u == 0) ? 0 : (_rows - u);
                for (int v = 0; v < _cols; v++)
                {
                    int vMirror = (v == 0) ? 0 : (_cols - v);
                    int idx = (u * _cols) + v;
                    int idxMirror = (uMirror * _cols) + vMirror;

                    bool isDc = (u == 0) && (v == 0);
                    bool isNyquistRow = ((_rows % 2) == 0) && (u == halfRows);
                    bool isNyquistCol = ((_cols % 2) == 0) && (v == (_cols / 2));
                    bool isSelfConjugate = isDc || (isNyquistRow && (v == 0)) || (isNyquistCol && (u == 0)) || (isNyquistRow && isNyquistCol);

                    if (isSelfConjugate)
                    {
                        phaseMatrix[idx] = 0.0;
                        continue;
                    }

                    if (idx == idxMirror)
                    {
                        phaseMatrix[idx] = 0.0;
                        continue;
                    }

                    phaseMatrix[idxMirror] = -phaseMatrix[idx];
                }
            }
        }
    }
}
