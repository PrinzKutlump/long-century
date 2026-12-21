#nullable enable
using System;

namespace LongCentury.Sim;

/// <summary>
/// V8's Math.pow, bit for bit (GODOT_PLAN §8 rule 5: one shared helper where the maths library differs). The reference
/// answers come from Node 22 (V8 12.4), whose Math.pow is the fdlibm pow in v8/src/base/ieee754.cc; .NET's Math.Pow calls
/// the C library and differs in the last digit for about 7% of cubes (for example 0.036904761904761905 ** 3). Ported line
/// for line from V8 12.4 (BSD licence: Copyright (C) 2004 by Sun Microsystems, Inc. Permission to use, copy, modify, and
/// distribute this software is freely granted, provided that this notice is preserved).
/// </summary>
public static class JsMath
{
    private static readonly double[] Bp = [1.0, 1.5], DpH = [0.0, 5.84962487220764160156e-01], DpL = [0.0, 1.35003920212974897128e-08];

    private const double Zero = 0.0, One = 1.0, Two = 2.0, Two53 = 9007199254740992.0, Huge = 1.0e300, Tiny = 1.0e-300,
        L1 = 5.99999999999994648725e-01, L2 = 4.28571428578550184252e-01, L3 = 3.33333329818377432918e-01,
        L4 = 2.72728123808534006489e-01, L5 = 2.30660745775561754067e-01, L6 = 2.06975017800338417784e-01,
        P1 = 1.66666666666666019037e-01, P2 = -2.77777777770155933842e-03, P3 = 6.61375632143793436117e-05,
        P4 = -1.65339022054652515390e-06, P5 = 4.13813679705723846039e-08,
        Lg2 = 6.93147180559945286227e-01, Lg2H = 6.93147182464599609375e-01, Lg2L = -1.90465429995776804525e-09,
        Ovt = 8.0085662595372944372e-17, Cp = 9.61796693925975554329e-01, CpH = 9.61796700954437255859e-01,
        CpL = -7.02846165095275826516e-09, Ivln2 = 1.44269504088896338700e+00, Ivln2H = 1.44269502162933349609e+00,
        Ivln2L = 1.92596299112661746887e-08;

    private static int Hi(double x) => (int)(BitConverter.DoubleToInt64Bits(x) >> 32);

    private static uint Lo(double x) => (uint)BitConverter.DoubleToInt64Bits(x);

    private static double Make(int hi, uint lo) => BitConverter.Int64BitsToDouble(((long)hi << 32) | lo);

    private static double SetLow(double x, uint lo) => Make(Hi(x), lo);

    private static double SetHigh(double x, int hi) => Make(hi, Lo(x));

    /// <summary>Node 22's V8 fdlibm log10, including the rounding of its reduced natural logarithm.</summary>
    // From V8 12.4 src/base/ieee754.cc (Sun Microsystems' fdlibm notice above).
    public static double Log10(double x)
    {
        if (x == 0) return double.NegativeInfinity;
        if (x < 0) return double.NaN;
        if (!double.IsFinite(x)) return x;

        var exponent = 0;
        var high = Hi(x);
        if (high < 0x00100000)
        {
            exponent -= 54;
            x *= 18014398509481984.0;
            high = Hi(x);
        }

        exponent += (high >> 20) - 1023;
        var negativeExponent = exponent < 0 ? 1 : 0;
        var reduced = SetHigh(x, (high & 0x000fffff) | ((1023 - negativeExponent) << 20));
        var y = exponent + negativeExponent;
        var low = y * 3.69423907715893078616e-13 + 4.34294481903251816668e-01 * ReducedLog(reduced);
        return low + y * 3.01029995663611771306e-01;
    }

    private static double ReducedLog(double x)
    {
        const double ln2High = 6.93147180369123816490e-01, ln2Low = 1.90821492927058770002e-10;
        var high = Hi(x);
        var exponent = (high >> 20) - 1023;
        high &= 0x000fffff;
        var adjust = (high + 0x95f64) & 0x100000;
        x = SetHigh(x, high | (adjust ^ 0x3ff00000));
        exponent += adjust >> 20;
        var f = x - 1;
        if (((2 + high) & 0x000fffff) < 3)
        {
            if (f == 0) return exponent * ln2High + exponent * ln2Low;
            var remainder = f * f * (.5 - .33333333333333333 * f);
            return exponent == 0 ? f - remainder : exponent * ln2High - ((remainder - exponent * ln2Low) - f);
        }

        var s = f / (2 + f);
        var z = s * s;
        var w = z * z;
        var even = w * (3.999999999940941908e-01 + w * (2.222219843214978396e-01 + w * 1.531383769920937332e-01));
        var odd = z * (6.666666666666735130e-01 + w * (2.857142874366239149e-01
            + w * (1.818357216161805012e-01 + w * 1.479819860511658591e-01)));
        var r = odd + even;
        if (((high - 0x6147a) | (0x6b851 - high)) > 0)
        {
            var halfSquare = .5 * f * f;
            return exponent == 0 ? f - (halfSquare - s * (halfSquare + r))
                : exponent * ln2High - ((halfSquare - (s * (halfSquare + r) + exponent * ln2Low)) - f);
        }
        return exponent == 0 ? f - s * (f - r) : exponent * ln2High - ((s * (f - r) - exponent * ln2Low) - f);
    }

    /// <summary>Math.pow(x, y) as Node 22 computes it.</summary>
    public static double Pow(double x, double y)
    {
        double z, ax, zH, zL, pH, pL, y1, t1, t2, r, s, t, u, v, w;
        int i, j, k, yisint, n;
        int hx = Hi(x), hy = Hi(y);
        uint lx = Lo(x), ly = Lo(y);
        int ix = hx & 0x7fffffff, iy = hy & 0x7fffffff;

        if ((iy | (int)ly) == 0) return One;
        if (ix > 0x7ff00000 || (ix == 0x7ff00000 && lx != 0) || iy > 0x7ff00000 || (iy == 0x7ff00000 && ly != 0)) return x + y;

        yisint = 0;
        if (hx < 0)
        {
            if (iy >= 0x43400000) yisint = 2;
            else if (iy >= 0x3ff00000)
            {
                k = (iy >> 20) - 0x3ff;
                if (k > 20)
                {
                    j = (int)(ly >> (52 - k));
                    if ((j << (52 - k)) == (int)ly) yisint = 2 - (j & 1);
                }
                else if (ly == 0)
                {
                    j = iy >> (20 - k);
                    if ((j << (20 - k)) == iy) yisint = 2 - (j & 1);
                }
            }
        }

        if (ly == 0)
        {
            if (iy == 0x7ff00000)
            {
                if (((ix - 0x3ff00000) | (int)lx) == 0) return y - y;
                if (ix >= 0x3ff00000) return hy >= 0 ? y : Zero;
                return hy < 0 ? -y : Zero;
            }
            if (iy == 0x3ff00000) return hy < 0 ? One / x : x;
            if (hy == 0x40000000) return x * x;
            if (hy == 0x3fe00000 && hx >= 0) return Math.Sqrt(x);
        }

        ax = Math.Abs(x);
        if (lx == 0 && (ix == 0x7ff00000 || ix == 0 || ix == 0x3ff00000))
        {
            z = ax;
            if (hy < 0) z = One / z;
            if (hx < 0)
            {
                if (((ix - 0x3ff00000) | yisint) == 0) z = double.NaN;
                else if (yisint == 1) z = -z;
            }
            return z;
        }

        n = (hx >> 31) + 1;
        if ((n | yisint) == 0) return double.NaN;
        s = One;
        if ((n | (yisint - 1)) == 0) s = -One;

        if (iy > 0x41e00000)
        {
            if (iy > 0x43f00000)
            {
                if (ix <= 0x3fefffff) return hy < 0 ? Huge * Huge : Tiny * Tiny;
                if (ix >= 0x3ff00000) return hy > 0 ? Huge * Huge : Tiny * Tiny;
            }
            if (ix < 0x3fefffff) return hy < 0 ? s * Huge * Huge : s * Tiny * Tiny;
            if (ix > 0x3ff00000) return hy > 0 ? s * Huge * Huge : s * Tiny * Tiny;
            t = ax - One;
            w = t * t * (0.5 - t * (0.3333333333333333333333 - t * 0.25));
            u = Ivln2H * t;
            v = t * Ivln2L - w * Ivln2;
            t1 = SetLow(u + v, 0);
            t2 = v - (t1 - u);
        }
        else
        {
            double ss, s2, sH, sL, tH, tL;
            n = 0;
            if (ix < 0x00100000)
            {
                ax *= Two53;
                n -= 53;
                ix = Hi(ax);
            }
            n += (ix >> 20) - 0x3ff;
            j = ix & 0x000fffff;
            ix = j | 0x3ff00000;
            if (j <= 0x3988E) k = 0;
            else if (j < 0xBB67A) k = 1;
            else
            {
                k = 0;
                n += 1;
                ix -= 0x00100000;
            }
            ax = SetHigh(ax, ix);

            u = ax - Bp[k];
            v = One / (ax + Bp[k]);
            ss = u * v;
            sH = SetLow(ss, 0);
            tH = SetHigh(Zero, ((ix >> 1) | 0x20000000) + 0x00080000 + (k << 18));
            tL = ax - (tH - Bp[k]);
            sL = v * ((u - sH * tH) - sH * tL);
            s2 = ss * ss;
            r = s2 * s2 * (L1 + s2 * (L2 + s2 * (L3 + s2 * (L4 + s2 * (L5 + s2 * L6)))));
            r += sL * (sH + ss);
            s2 = sH * sH;
            tH = SetLow(3.0 + s2 + r, 0);
            tL = r - ((tH - 3.0) - s2);
            u = sH * tH;
            v = sL * tH + tL * ss;
            pH = SetLow(u + v, 0);
            pL = v - (pH - u);
            zH = CpH * pH;
            zL = CpL * pH + pL * Cp + DpL[k];
            t = n;
            t1 = SetLow(((zH + zL) + DpH[k]) + t, 0);
            t2 = zL - (((t1 - t) - DpH[k]) - zH);
        }

        y1 = SetLow(y, 0);
        pL = (y - y1) * t1 + y * t2;
        pH = y1 * t1;
        z = pL + pH;
        j = Hi(z);
        i = (int)Lo(z);
        if (j >= 0x40900000)
        {
            if (((j - 0x40900000) | i) != 0) return s * Huge * Huge;
            if (pL + Ovt > z - pH) return s * Huge * Huge;
        }
        else if ((j & 0x7fffffff) >= 0x4090cc00)
        {
            if ((int)((uint)j - 0xc090cc00u | (uint)i) != 0) return s * Tiny * Tiny;
            if (pL <= z - pH) return s * Tiny * Tiny;
        }

        i = j & 0x7fffffff;
        k = (i >> 20) - 0x3ff;
        n = 0;
        if (i > 0x3fe00000)
        {
            n = j + (0x00100000 >> (k + 1));
            k = ((n & 0x7fffffff) >> 20) - 0x3ff;
            t = SetHigh(Zero, n & ~(0x000fffff >> k));
            n = ((n & 0x000fffff) | 0x00100000) >> (20 - k);
            if (j < 0) n = -n;
            pH -= t;
        }
        t = SetLow(pL + pH, 0);
        u = t * Lg2H;
        v = (pL - (t - pH)) * Lg2 + t * Lg2L;
        z = u + v;
        w = v - (z - u);
        t = z * z;
        t1 = z - t * (P1 + t * (P2 + t * (P3 + t * (P4 + t * P5))));
        r = (z * t1) / ((t1 - Two) - (w + z * w));
        z = One - (r - z);
        j = Hi(z);
        j += (int)((uint)n << 20);
        if ((j >> 20) <= 0) z = Math.ScaleB(z, n);
        else z = SetHigh(z, Hi(z) + (int)((uint)n << 20));
        return s * z;
    }

    private static readonly double[] ExpLn2Hi = [6.93147180369123816490e-01, -6.93147180369123816490e-01];
    private static readonly double[] ExpLn2Lo = [1.90821492927058770002e-10, -1.90821492927058770002e-10];
    private static readonly double[] ExpHalf = [0.5, -0.5];

    private const double ExpOverflow = 7.09782712893383973096e+02, ExpUnderflow = -7.45133219101941108420e+02,
        ExpInvLn2 = 1.44269504088896338700e+00, Twom1000 = 9.33263618503218878990e-302,
        ExpP1 = 1.66666666666666019037e-01, ExpP2 = -2.77777777770155933842e-03, ExpP3 = 6.61375632143793436117e-05,
        ExpP4 = -1.65339022054652515390e-06, ExpP5 = 4.13813679705723846039e-08;

    /// <summary>Node 22's V8 Math.exp: fdlibm e_exp.c as in V8 12.4 src/base/ieee754.cc (same Sun notice as above). Math.Exp
    /// calls the C library, which can differ in the last bit between platforms, so simulation code uses this instead.</summary>
    public static double Exp(double x)
    {
        var hx = Hi(x);
        var xsb = (int)((uint)hx >> 31) & 1;
        hx &= 0x7fffffff;
        if (hx >= 0x40862E42)
        {
            if (hx >= 0x7ff00000)
            {
                if (((uint)(hx & 0xfffff) | Lo(x)) != 0) return x + x;
                return xsb == 0 ? x : Zero;
            }
            if (x > ExpOverflow) return Huge * Huge;
            if (x < ExpUnderflow) return Twom1000 * Twom1000;
        }

        var k = 0;
        var hi = 0.0;
        var lo = 0.0;
        if (hx > 0x3fd62e42)
        {
            if (hx < 0x3FF0A2B2)
            {
                hi = x - ExpLn2Hi[xsb];
                lo = ExpLn2Lo[xsb];
                k = 1 - xsb - xsb;
            }
            else
            {
                k = (int)(ExpInvLn2 * x + ExpHalf[xsb]);
                var t = (double)k;
                hi = x - t * ExpLn2Hi[0];
                lo = t * ExpLn2Lo[0];
            }
            x = hi - lo;
        }
        else if (hx < 0x3e300000)
        {
            if (Huge + x > One) return One + x;
        }
        else k = 0;

        var sq = x * x;
        var c = x - sq * (ExpP1 + sq * (ExpP2 + sq * (ExpP3 + sq * (ExpP4 + sq * ExpP5))));
        if (k == 0) return One - ((x * c) / (c - Two) - x);
        var y = One - ((lo - (x * c) / (Two - c)) - hi);
        if (k >= -1021) return SetHigh(y, Hi(y) + (k << 20));
        return SetHigh(y, Hi(y) + ((k + 1000) << 20)) * Twom1000;
    }
}
