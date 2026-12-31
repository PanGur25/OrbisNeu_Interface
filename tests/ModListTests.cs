// Checks of the list of mods: how it is read, changed and written back
using System;
using SpacerUnion;
using SpacerUnion.Common;

class ModListTests {
    static int checks;
    static void Check(bool result,string text){if(!result)throw new Exception(text);++checks;}

    static int Main(){
        try {
            var mods=ModList.Parse(@"+Data\ModVDF\A.mod|-Data\ModVDF\B.mod||broken|+data\modvdf\a.mod");
            Check(mods.Count==2&&mods[0].Enabled&&!mods[1].Enabled&&mods[1].Name=="B.mod","List of mods skips empty, broken and repeated entries");
            Check(ModList.Format(mods)==@"+Data\ModVDF\A.mod|-Data\ModVDF\B.mod"&&ModList.CountEnabled(mods)==1,"List of mods is written back as it was read");
            Check(ModList.Parse(null).Count==0&&ModList.Format(ModList.Parse(""))=="","Empty list of mods");
            const string folders="+a.mod|>01Off|*b.mod|-c.mod|>10In|*d.mod|<|<|>11On|+e.mod|<";
            var modTree=ModList.Parse(folders);
            Check(modTree.Count==3&&!modTree[1].Enabled&&modTree[1].Expanded&&modTree[1].Children.Count==3&&!modTree[1].Children[2].Expanded&&ModList.Format(modTree)==folders,"Mod folders are written back as they were read");
            Check(ModList.CountEnabled(modTree)==2,"A folder which is off switches off everything in it");
            modTree[1].Enabled=true;
            Check(ModList.Format(modTree)=="+a.mod|>11Off|+b.mod|-c.mod|>10In|+d.mod|<|<|>11On|+e.mod|<","A folder which is on again gives back the old marks");
            Check(!ModList.Move(modTree,modTree[1],modTree[1].Children[2].Children,null)&&!ModList.Move(modTree,modTree[1],modTree[1].Children,null),"A folder cannot go into itself");
            Check(ModList.Move(modTree,modTree[0],modTree[1].Children,modTree[1].Children[1])&&ModList.Move(modTree,modTree[1],modTree[0].Children,null)&&ModList.Format(modTree)==">11Off|+b.mod|+a.mod|-c.mod|>10In|+d.mod|<|>11On|+e.mod|<|<","Archives and folders are moved");
            ModList.Remove(modTree,modTree[0]);
            Check(modTree.Count==5&&modTree[0].Path=="b.mod"&&ModList.Has(modTree,"E.MOD"),"A removed folder leaves its archives in the list");
            Check(ModList.CleanTitle(" a|b;c=\"d ")=="abcd"&&ModList.Format(ModList.Parse(">1"))==""&&ModList.Format(ModList.Parse("<|+a|>11F|+b"))=="+a|>11F|+b|<","Bad names and unfinished folders");
            Check(ModList.FromGameFolder(@"C:\Game",@"c:\game\Data\X.mod")==@"Data\X.mod"&&ModList.FromGameFolder(@"C:\Game",@"C:\Game2\X.mod")==null,"Path of a mod begins in the folder of the game");
            Console.WriteLine("PASS: "+checks+" checks of the list of mods");
            return 0;
        }catch(Exception e){Console.Error.WriteLine(e);return 1;}
    }
}
