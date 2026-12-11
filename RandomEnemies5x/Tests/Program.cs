using System;
using System.Reflection;
using Il2Cpp;
using MelonLoader;
using RandomEnemies5x;

static class Tests
{
    static int passed;
    const BindingFlags Flags = BindingFlags.Static | BindingFlags.NonPublic;
    static object Call(string method, params object[] args) => typeof(Mod).GetMethod(method,Flags).Invoke(null,args);
    static void Check(bool ok,string name) { if (!ok) throw new Exception(name); passed++; }
    static void Active(bool value) => typeof(Mod).GetField("active",Flags).SetValue(null,value);
    static void Main()
    {
        Active(true);
        // Actual production prefix is compiled into this harness, not reimplemented.
        for (int type=0;type<=10;type++)
        for (int level=-5;level<=5;level++)
        {
            var data = new CustomDifficultyData();
            data.SetDifficultyLv((CustomDifficultyType)type,level);
            object[] args = {data,(CustomDifficultyType)type,123f};
            bool runOriginal = (bool)Call("RatePrefix",args);
            bool expected = (type==5 || type==6) && level==5;
            Check(runOriginal != expected && (float)args[2] == (expected ? 4f : 123f),$"type={type}, level={level}");
            Check(data.GetDifficultyLv(type)==level,"save level never mutated");
        }
        var max = new CustomDifficultyData(); max.SetDifficultyLv(CustomDifficultyType.randomEnemyStrength,5);
        max.SetDifficultyLv(CustomDifficultyType.randomEnemyNum,5);
        Active(false);
        object[] off = {max,CustomDifficultyType.randomEnemyNum,17f};
        Check((bool)Call("RatePrefix",off) && (float)off[2]==17f,"disabled passes through");
        Active(true);
        object[] empty = {null,CustomDifficultyType.randomEnemyNum,17f};
        Check((bool)Call("RatePrefix",empty),"null safe");
        foreach (int type in new[]{5,6})
        {
            object[] label = {max,type,"old +100%"}; Call("DescribePostfix",label);
            Check(((string)label[2]).Contains("+400% (5x)"),"max label matches rate");
            object[] rate = {max,(CustomDifficultyType)type,0f}; Call("RatePrefix",rate);
            Check(1f+(float)rate[2]==5f,"native additive convention gives 5x not 6x");
        }
        object[] unrelated = {max,0,"original label"}; Call("DescribePostfix",unrelated);
        Check((string)unrelated[2]=="original label","other UI unchanged");
        object[] begin = {typeof(PlotController).GetMethod("GetRandomEnemyNum"),null}; Call("BeginTrace",begin);
        object[] runtime = {max,CustomDifficultyType.randomEnemyNum,0f}; Call("RatePrefix",runtime);
        Call("CountPostfix",25);
        Check(Call("EndTrace",null,begin[1])==null,"success passes through");
        Check(MelonLogger.Messages.Count==1 && MelonLogger.Messages[0].Contains("number5xReads=1") && MelonLogger.Messages[0].Contains("finalEnemyCount=25"),"gameplay diagnostic records consumed rate and count");
        Call("BeginTrace",begin); var error=new Exception("original");
        Check(ReferenceEquals(Call("EndTrace",error,begin[1]),error),"does not swallow gameplay exceptions");
        Check(typeof(Mod).GetField("current",Flags).GetValue(null)==null,"trace scope restored");
        Console.WriteLine($"{passed}/{passed} managed assertions passed. Native IL2CPP/gameplay runtime NOT tested by this harness.");
    }
}
