namespace RedFilter.Core;
public readonly struct ColorMatrix
{
    public readonly double[] M;
    public ColorMatrix(double[] m) { if(m.Length!=25) throw new ArgumentException("5x5 matrix required"); M=m; }
    public static ColorMatrix Identity => Diagonal(1,1,1,1,1);
    public static ColorMatrix Diagonal(double r,double g,double b,double a=1,double w=1) { var m=new double[25]; m[0]=r;m[6]=g;m[12]=b;m[18]=a;m[24]=w;return new(m); }
    public static ColorMatrix operator *(ColorMatrix a, ColorMatrix b) { var r=new double[25]; for(int row=0;row<5;row++) for(int col=0;col<5;col++) for(int k=0;k<5;k++) r[row*5+col]+=a.M[row*5+k]*b.M[k*5+col]; return new(r); }
    public float[] ToFloat() => M.Select(x=>(float)x).ToArray();
    public bool NearlyEquals(ColorMatrix other,double eps=1e-5) { for(int i=0;i<25;i++) if(Math.Abs(M[i]-other.M[i])>eps)return false; return true; }
}
