/*
* Copyright 2007 ZXing authors
*
* Licensed under the Apache License, Version 2.0 (the "License");
* you may not use this file except in compliance with the License.
* You may obtain a copy of the License at
*
*      http://www.apache.org/licenses/LICENSE-2.0
*
* Unless required by applicable law or agreed to in writing, software
* distributed under the License is distributed on an "AS IS" BASIS,
* WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
* See the License for the specific language governing permissions and
* limitations under the License.
*/
using System;

using ZXing.Common;

namespace ColorZXing.QrCore
{
    /// <summary> <p>Encapsulates data masks for the data bits in a QR code, per ISO 18004:2006 6.8. Implementations
    /// of this class can un-mask a raw BitMatrix. For simplicity, they will unmask the entire BitMatrix,
    /// including areas used for finder patterns, timing patterns, etc. These areas should be unused
    /// after the point they are unmasked anyway.</p>
    /// 
    /// <p>Note that the diagram in section 6.8.1 is misleading since it indicates that i is column position
    /// and j is row position. In fact, as the text says, i is row position and j is column position.</p>
    /// 
    /// </summary>
    /// <author>Sean Owen</author>
    internal static class DataMask
    {
        /// <summary> See ISO 18004:2006 6.8.1</summary>
        /// <summary> <p>Implementations of this method reverse the data masking process applied to a QR Code and
        /// make its bits ready to read.</p>
        /// </summary>
        /// <param name="reference"></param>
        /// <param name="bits">representation of QR Code bits</param>
        /// <param name="dimension">dimension of QR Code, represented by bits, being unmasked</param>
        internal static void unmaskBitMatrix(int reference, BitMatrix bits, int dimension)
        {
            if (reference < 0 || reference > 7)
            {
                throw new System.ArgumentException();
            }

            // Keep this loop local and branch-predictable. BitMatrix.flipWhen invokes a
            // delegate for every module, which is measurable on v20+ symbols.
            for (int y = 0; y < dimension; y++)
                for (int x = 0; x < dimension; x++)
                    if (IsMasked(reference, y, x)) bits.flip(x, y);
        }

        private static bool IsMasked(int reference, int x, int y)
        {
            switch (reference)
            {
                case 0: return ((x + y) & 1) == 0;
                case 1: return (x & 1) == 0;
                case 2: return y % 3 == 0;
                case 3: return (x + y) % 3 == 0;
                case 4: return (((x >> 1) + (y / 3)) & 1) == 0;
                case 5: return (x * y) % 6 == 0;
                case 6: return (x * y) % 6 < 3;
                default: return ((x + y + ((x * y) % 3)) & 1) == 0;
            }
        }
    }
}
