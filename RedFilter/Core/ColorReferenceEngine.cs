using RedFilter.Models;
namespace RedFilter.Core;
public static class ColorReferenceEngine
{
    // MAGCOLOREFFECT convention used by Microsoft's grayscale sample: output columns receive input rows.
    // Fixed RedFilter order: Grayscale -> exclusive Red/Warmth -> Reduce White Point.
    public static ColorMatrix Compose(FilterState raw)
    {
        var s=raw.Validated(); if(!s.MasterEnabled) return ColorMatrix.Identity;
        var result=ColorMatrix.Identity;
        if(s.GrayscaleEnabled) result = result * Grayscale();
        result = s.ColorMode switch { ColorMode.Red => result * Red(s.RedIntensity,s.RedBrightness), ColorMode.Warmth => result * Warmth(s.Warmth), _ => result };
        if(s.WhitePointEnabled) result = result * ReduceWhitePoint(s.WhitePointStrength);
        return result;
    }
    public static ColorMatrix Grayscale()
    {
        // Rec.709/sRGB luminance coefficients. Calibration target is iPhone Grayscale; algorithm versioned in settings.
        double r=.2126,g=.7152,b=.0722; var m=ColorMatrix.Identity.M.ToArray();
        m[0]=r;m[1]=r;m[2]=r; m[5]=g;m[6]=g;m[7]=g; m[10]=b;m[11]=b;m[12]=b; return new(m);
    }
    public static ColorMatrix Red(double intensityPct,double brightnessPct)
    {
        double t=Math.Clamp(intensityPct/100.0,0,1), br=Math.Clamp(brightnessPct/100.0,0,1);
        double lr=.2126*br,lg=.7152*br,lb=.0722*br; var m=new double[25];
        // Blend identity with luminance-to-red monochrome. Full strength yields red-only output.
        m[0]=(1-t)+t*lr; m[5]=t*lg; m[10]=t*lb; m[6]=1-t; m[12]=1-t; m[18]=1;m[24]=1; return new(m);
    }
    public static ColorMatrix Warmth(double pct)
    {
        double t=Math.Clamp(pct/100.0,0,1);
        // Matrix-compatible Night Shift-inspired approximation: preserve red, progressively attenuate blue and modestly green.
        // The reference architecture permits replacement with calibrated white-point adaptation after iPhone measurements.
        double g=1-.22*t, b=1-.68*t; return ColorMatrix.Diagonal(1,g,b);
    }
    public static ColorMatrix ReduceWhitePoint(double pct)
    {
        // Candidate v1 attenuation model; deliberately isolated/versioned because Apple does not publish its transfer curve.
        double t=Math.Clamp(pct/100.0,0,1); double gain=1-.75*t; return ColorMatrix.Diagonal(gain,gain,gain);
    }
}
