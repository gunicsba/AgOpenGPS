// Time of CToolPilot per GPS position. Run with run.sh
using System; using System.Diagnostics; using System.Collections.Generic; using AgOpenGPS;
static class Bench {
  const double Dt=0.1, Hitch=1, Wb=2.6; static Stopwatch sw=new Stopwatch();
  static double X(double y,double amp){ return amp*Math.Sin(y/12.0); }
  // cold=true restarts the plan every tick, which forces the 12 round case
  static void Run(string name,double amp,double tank,bool cold,double startEast,int ticks,bool print){
    var pilot=new CToolPilot{sharpRadius=6}; var line=new CToolGuide(); double trail=6, v=2.2;
    double e=startEast,n=0,h=amp==0?0:Math.Atan(amp/12.0),wheel=0;
    double fe=e-Math.Sin(h)*(Hitch+tank),fn=n-Math.Cos(h)*(Hitch+tank);
    double te=fe-Math.Sin(h)*trail,tn=fn-Math.Cos(h)*trail;
    var ms=new List<double>(ticks); double worstOff=0; int gc0=GC.CollectionCount(0); var cpu0=Process.GetCurrentProcess().TotalProcessorTime;
    for(int i=0;i<ticks;i++){
      if(cold) pilot.Stop();
      sw.Restart();
      line.ClearLine();
      if(amp==0){ line.AddPoint(0,-300); line.AddPoint(0,n+600);} 
      else { double b=Math.Floor(n)-25; for(int k=0;k<75;k++) line.AddPoint(X(b+k,amp),b+k); }
      bool ok=line.Measure(e,n,te,tn,Hitch+tank+trail);
      pilot.tankLength=tank; pilot.tankEast=fe; pilot.tankNorth=fn;
      pilot.Update(line,e,n,h,te,tn,Hitch,trail,wheel,1,Wb,35,20,0.15,v,Dt);
      sw.Stop(); ms.Add(sw.Elapsed.TotalMilliseconds);
      if(!ok) throw new Exception("not measured "+name+" tick "+i);
      if(i>150) worstOff=Math.Max(worstOff,Math.Abs(te-X(tn,amp)));
      wheel+=Math.Max(-2,Math.Min(2,pilot.steerAngle-wheel));
      h+=v*Dt*Math.Tan(wheel*Math.PI/180)/Wb; e+=v*Dt*Math.Sin(h); n+=v*Dt*Math.Cos(h);
      double he=e-Math.Sin(h)*Hitch,hn=n-Math.Cos(h)*Hitch;
      if(tank>0){ double a=he-fe,b2=hn-fn,s=Math.Sqrt(a*a+b2*b2); fe+=a*(1-tank/s); fn+=b2*(1-tank/s); he=fe; hn=fn; }
      double de=he-te,dn=hn-tn,z=Math.Sqrt(de*de+dn*dn); te+=de*(1-trail/z); tn+=dn*(1-trail/z);
    }
    var cpu=(Process.GetCurrentProcess().TotalProcessorTime-cpu0).TotalMilliseconds/ticks; if(!print) return; ms.Sort(); double sum=0; foreach(var m in ms) sum+=m;
    Console.WriteLine("{0,-34} cpu {7:F3} avg {1:F3}  p10 {8:F3} p50 {2:F3}  p99 {3:F3}  max {4:F3} ms | tool off max {5:F2} m | gc {6}",name,sum/ticks,ms[ticks/2],ms[(int)(ticks*0.99)],ms[ticks-1],worstOff,GC.CollectionCount(0)-gc0,cpu,ms[ticks/10]);
  }
  static void Main(){
    Console.WriteLine("CLR {0}, {1} bit",Environment.Version,IntPtr.Size*8);
    foreach(bool p in new[]{false,true}){ int t=p?1000:200;
      Run("straight, 1 trailer",0,0,false,3,t,p); Run("winding, 1 trailer",3,0,false,3,t,p);
      Run("winding, 2 trailers",3,3,false,3,t,p); Run("winding, 12 rounds every tick",3,0,true,3,t/3,p);
      Run("winding, 2 trailers, 12 rounds",3,3,true,3,t/3,p); }
  }
}
