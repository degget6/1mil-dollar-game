using System; using System.Text.Json;
namespace UnityEngine {
 public struct Vector2 { public float x,y; public Vector2(float a,float b){x=a;y=b;}
  public static Vector2 up=>new Vector2(0,1); public static Vector2 right=>new Vector2(1,0); public static Vector2 zero=>default;
  public float sqrMagnitude=>x*x+y*y; public float magnitude=>MathF.Sqrt(x*x+y*y);
  public Vector2 normalized{get{float m=magnitude;return m>1e-5f?new Vector2(x/m,y/m):default;}}
  public static float Dot(Vector2 a,Vector2 b)=>a.x*b.x+a.y*b.y;
  public static Vector2 ClampMagnitude(Vector2 v,float m){float q=v.sqrMagnitude;if(q>m*m){float l=MathF.Sqrt(q);return new Vector2(v.x/l*m,v.y/l*m);}return v;}
  public static Vector2 MoveTowards(Vector2 c,Vector2 t,float d){float a=t.x-c.x,b=t.y-c.y,q=a*a+b*b;if(q==0||(d>=0&&q<=d*d))return t;float l=MathF.Sqrt(q);return new Vector2(c.x+a/l*d,c.y+b/l*d);}
  public static Vector2 operator+(Vector2 a,Vector2 b)=>new Vector2(a.x+b.x,a.y+b.y); public static Vector2 operator-(Vector2 a,Vector2 b)=>new Vector2(a.x-b.x,a.y-b.y);
  public static Vector2 operator-(Vector2 a)=>new Vector2(-a.x,-a.y); public static Vector2 operator*(Vector2 a,float f)=>new Vector2(a.x*f,a.y*f); public static Vector2 operator*(float f,Vector2 a)=>a*f; public static Vector2 operator/(Vector2 a,float f)=>new Vector2(a.x/f,a.y/f);
  public static bool operator==(Vector2 a,Vector2 b)=>(a-b).sqrMagnitude<9.99999944E-11f; public static bool operator!=(Vector2 a,Vector2 b)=>!(a==b); public override bool Equals(object o)=>o is Vector2 v&&v.x==x&&v.y==y; public override int GetHashCode()=>0; public override string ToString()=>$"({x:0.0}, {y:0.0})"; }
 public static class Mathf { public const float PI=MathF.PI,Deg2Rad=PI/180,Rad2Deg=180/PI; public static float Sin(float f)=>MathF.Sin(f); public static float Log(float f,float p)=>MathF.Log(f,p); public static float Cos(float f)=>MathF.Cos(f); public static float Atan2(float a,float b)=>MathF.Atan2(a,b); public static float Sqrt(float f)=>MathF.Sqrt(f); public static float Exp(float f)=>MathF.Exp(f); public static float Pow(float a,float b)=>MathF.Pow(a,b); public static float Abs(float f)=>MathF.Abs(f); public static float Round(float f)=>MathF.Round(f);
  public static float Min(float a,float b)=>a<b?a:b; public static float Max(float a,float b)=>a>b?a:b; public static int Min(int a,int b)=>a<b?a:b; public static int Max(int a,int b)=>a>b?a:b; public static float Clamp(float v,float a,float b)=>v<a?a:v>b?b:v; public static int Clamp(int v,int a,int b)=>v<a?a:v>b?b:v; public static float Clamp01(float v)=>Clamp(v,0,1); public static float Lerp(float a,float b,float t)=>a+(b-a)*Clamp01(t);
  public static int CeilToInt(float f)=>(int)MathF.Ceiling(f); public static int FloorToInt(float f)=>(int)MathF.Floor(f); public static int RoundToInt(float f)=>(int)MathF.Round(f);
  public static float Repeat(float t,float l)=>t-MathF.Floor(t/l)*l; public static float DeltaAngle(float a,float b){float d=(b-a)-MathF.Floor((b-a)/360)*360;return d>180?d-360:d;} public static float MoveTowardsAngle(float c,float t,float m){float d=DeltaAngle(c,t);if(-m<d&&d<m)return t;t=c+d;return MathF.Abs(t-c)<=m?t:c+MathF.Sign(t-c)*m;} }
 public static class JsonUtility { static readonly JsonSerializerOptions o=new JsonSerializerOptions{IncludeFields=true}; public static T FromJson<T>(string s)=>JsonSerializer.Deserialize<T>(s,o); }
 public class TextAsset { public string text; public byte[] bytes; } public static class Resources { public static T Load<T>(string s)=>default; }
}
