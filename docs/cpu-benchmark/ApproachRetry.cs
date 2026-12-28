// Does the smarter search find a way when it is tried again at the next positions? Run with run.sh
using System; using System.Collections.Generic; using AgOpenGPS;
static class Retry {
 static void Main(){
  double[] E={-20,-10,-5,-2,1,3,8,15},A={-45,-15,0,30,70},T={4,9},V={1.5,3.5},C={0,60};
  int n=0,smartOk=0,bothNo=0,lost=0,saved=0,late=0; var tries=new List<int>(); var clock=System.Diagnostics.Stopwatch.StartNew(); double most=0;
  for(int z=0;z<320&&clock.Elapsed.TotalSeconds<40;z++){ int j=(z*131)%320; double e=E[j%8],h=A[j/8%5]*Math.PI/180,t=T[j/40%2],v=V[j/80%2],cu=C[j/160]; n++;
   double y=0,L=1+t,te=e-Math.Sin(h)*L,tn=-Math.Cos(h)*L,wheel=0; bool full=false; double e0=e;
   for(int k=0;k<=20;k++){
    var l=new CToolGuide(); if(cu==0){l.AddPoint(0,-300);l.AddPoint(0,300);} else for(int i=-30;i<120;i++){double a=i/cu; l.AddPoint(cu*(1-Math.Cos(a)),cu*Math.Sin(a));}
    l.Measure(e,y,te,tn,L);
    var s=new CToolApproach{smart=true,maxPast=0.6,maxAngle=45}; s.Update(l,e,y,h,te,tn,1,wheel,2.6,35,4,v,0.1); most=Math.Max(most,s.chooseMs);
    if(s.isActive){ if(k==0) smartOk++; else if(full){saved++;tries.Add(k);} else late++; break; }
    if(k==0){ var f=new CToolApproach{smart=false,maxPast=0.6,maxAngle=45}; f.Update(l,e,y,h,te,tn,1,wheel,2.6,35,4,v,0.1); full=f.isActive;
      if(full){lost++;Console.WriteLine("lost: east {0} deg {1} trail {2} v {3} curve {4}",e0,A[j/8%5],t,v,cu);} else bothNo++; }
    // normal guidance: pure pursuit with 4 m look ahead, wheels 20 deg/s
    l.PointAt(l.vehicleAlong+4); double ge=l.pointEast-e,gn=l.pointNorth-y; double lat=ge*Math.Cos(h)-gn*Math.Sin(h);
    double want=Math.Atan(2*2.6*lat/(ge*ge+gn*gn))*180/Math.PI; want=Math.Max(-35,Math.Min(35,want)); wheel+=Math.Max(-2,Math.Min(2,want-wheel));
    h+=v*0.1*Math.Tan(wheel*Math.PI/180)/2.6; e+=v*0.1*Math.Sin(h); y+=v*0.1*Math.Cos(h);
    double de=e-Math.Sin(h)-te,dn=y-Math.Cos(h)-tn,q=Math.Sqrt(de*de+dn*dn); 
    // te,tn is the axle, behindAxle is 0
    te+=de*(1-t/q); tn+=dn*(1-t/q); } }
  Console.WriteLine("cases {0} in {1:F0} s; smart at once {2}; full search only {3}, of these found within 20 more positions {4} [tries: {5}]; neither at first {6}, of these found later {7}; longest smart {8:F0} ms",n,clock.Elapsed.TotalSeconds,smartOk,lost,saved,string.Join(",",tries),bothNo,late,most); } }
