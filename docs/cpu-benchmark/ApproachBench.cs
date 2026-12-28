// Full search of CToolApproach against the smarter one (ChooseSmart). Run with run.sh
using System; using System.Collections.Generic; using AgOpenGPS;
static class App { 
 static CToolApproach One(bool smart,double east,double deg,double trail,double speed,double curve,out bool chose){
  var ap=new CToolApproach{smart=smart,maxPast=0.6,maxAngle=45}; var l=new CToolGuide();
  if(curve==0){l.AddPoint(0,-300);l.AddPoint(0,300);} else for(int i=-30;i<120;i++){double a=i/curve; l.AddPoint(curve*(1-Math.Cos(a)),curve*Math.Sin(a));}
  double h=deg*Math.PI/180, L=1+trail, te=east-Math.Sin(h)*L, tn=-Math.Cos(h)*L;
  l.Measure(east,0,te,tn,L); ap.Update(l,east,0,h,te,tn,1,0,2.6,35,4,speed,0.1); chose=ap.drives>0; return ap; }
 static void P(string n,List<double> v){ v.Sort(); double s=0; foreach(var x in v)s+=x; int c=v.Count; Console.WriteLine("{0,-18} avg {1,9:F2} p50 {2,9:F2} p95 {3,9:F2} max {4,9:F2}",n,s/c,v[c/2],v[(int)(c*.95)],v[c-1]); }
 static void Main(){ Console.WriteLine(IntPtr.Size*8+" bit"); bool c;
  for(int i=0;i<3;i++){One(false,-10,45,6,2,0,out c);One(true,-10,45,6,2,0,out c);} 
  var m=new List<double>[2]; var d=new List<double>[2]; var st=new List<double>[2]; for(int k=0;k<2;k++){m[k]=new List<double>();d[k]=new List<double>();st[k]=new List<double>();}
  var extra=new List<double>(); int act0=0,act1=0,lost=0,n=0; double w=0; string where="";
  double[] E={-20,-10,-5,-2,1,3,8,15},A={-45,-15,0,30,70},T={4,9},V={1.5,3.5},C={0,60}; var clock=System.Diagnostics.Stopwatch.StartNew();
  for(int z=0;z<320&&clock.Elapsed.TotalSeconds<22;z++){ int j=(z*131)%320; double e=E[j%8],a=A[j/8%5],t=T[j/40%2],v=V[j/80%2],cu=C[j/160];
   CToolApproach[] r=new CToolApproach[2]; bool ok=true; for(int q=0;q<2;q++){int k=(n+q)%2; r[k]=One(k==1,e,a,t,v,cu,out c); ok&=c;}
   n++; if(!ok) continue; for(int k=0;k<2;k++){m[k].Add(r[k].chooseMs);d[k].Add(r[k].drives);st[k].Add(r[k].steps);}
   double x=(r[1].chosen/r[0].chosen-1)*100; extra.Add(x); if(x>w){w=x;where=string.Format("east {0} deg {1} trail {2} v {3} curve {4}",e,a,t,v,cu);} 
   if(r[0].isActive)act0++; if(r[1].isActive)act1++; if(r[0].isActive&&!r[1].isActive)lost++; }
  Console.WriteLine("cases {0}, searched {1}",n,m[0].Count); P("ALL ms",m[0]);P("SMART ms",m[1]);P("ALL ways",d[0]);P("SMART ways",d[1]);P("ALL steps",st[0]);P("SMART steps",st[1]);P("SMART cost +%",extra);
  Console.WriteLine("way accepted: all {0}, smart {1}, lost with smart {2}; worst {3}",act0,act1,lost,where); } }
