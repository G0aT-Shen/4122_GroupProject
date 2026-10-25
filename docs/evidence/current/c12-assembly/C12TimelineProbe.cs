using System;
using System.IO;
using System.Reflection;
using System.Web.Script.Serialization;
using System.Collections.Generic;
class C12TimelineProbe
{
    static int Main(string[] args)
    {
        var type=Assembly.LoadFrom(args[0]).GetType("Whisper.Presentation.AssemblyTimeline",true);
        var rows=new JavaScriptSerializer().Deserialize<List<Dictionary<string,object>>>(File.ReadAllText(args[1]));
        int assertions=0;
        foreach(var row in rows)
        {
            float p=Convert.ToSingle(row["progress"]);
            foreach(var actor in new[]{"hero","doctor"})
            {
                var method=type.GetMethod(actor=="hero"?"HeroFrame":"DoctorFrame");
                object[] call=actor=="hero"?new object[]{p}:new object[]{p,121};
                int actual=(int)method.Invoke(null,call);
                if(actual!=Convert.ToInt32(row[actor]))throw new Exception("Preview/runtime mismatch: "+actor+" frame "+row["frame"]);
                assertions++;
            }
        }
        Console.WriteLine("C12 preview/runtime timeline: "+rows.Count+" samples, "+assertions+" matching actor-frame assertions. No Unity native execution.");
        return 0;
    }
}
