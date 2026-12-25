#if UNITY_EDITOR
using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace DigAndWonder.Editor
{
    [InitializeOnLoad]
    public static class UiVisualReview
    {
        const string Key="DW.UIReview.";
        static double next,deadline;
        static readonly BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
        static UiVisualReview(){if(SessionState.GetBool(Key+"active",false)) Attach();}
        static void Attach(){next=EditorApplication.timeSinceStartup+2;deadline=next+150;EditorApplication.update-=Tick;EditorApplication.update+=Tick;}
        public static void Run()
        {
            string output=Environment.GetEnvironmentVariable("DW_UI_REVIEW_DIR");
            if(string.IsNullOrEmpty(output))throw new Exception("Defina a pasta de saída da revisão.");
            Directory.CreateDirectory(output);
            SessionState.SetBool(Key+"active",true);SessionState.SetInt(Key+"step",0);
            var viewType=typeof(UnityEditor.Editor).Assembly.GetType("UnityEditor.GameView");
            var view=EditorWindow.GetWindow(viewType);view.Show();
            try
            {
                var asm=typeof(UnityEditor.Editor).Assembly;
                var sizesType=asm.GetType("UnityEditor.GameViewSizes");
                object sizes=sizesType.BaseType.GetProperty("instance",BindingFlags.Public|BindingFlags.Static|BindingFlags.FlattenHierarchy).GetValue(null);
                // O grupo precisa ser o da plataforma aberta, senão o tamanho é ignorado.
                object group=sizesType.GetMethod("GetGroup").Invoke(sizes,new[]{sizesType.GetProperty("currentGroupType").GetValue(sizes)});
                var sizeType=asm.GetType("UnityEditor.GameViewSize");
                var modeType=asm.GetType("UnityEditor.GameViewSizeType");
                object size=Activator.CreateInstance(sizeType,new[]{Enum.Parse(modeType,"FixedResolution"),(object)Dimension(0,540),Dimension(1,960),"DW portrait review"});
                group.GetType().GetMethod("AddCustomSize").Invoke(group,new[]{size});
                int count=(int)group.GetType().GetMethod("GetTotalCount").Invoke(group,null);
                viewType.GetProperty("selectedSizeIndex",BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic).SetValue(view,count-1);
            }
            catch(Exception e){Debug.LogWarning("[UIReview] GameView size: "+e.Message);}
            EditorApplication.isPlaying=true;Attach();
        }
        // DW_UI_REVIEW_SIZE=1600x900 confere a janela larga do Windows.
        static int Dimension(int index,int fallback)
        {
            string[] parts=(Environment.GetEnvironmentVariable("DW_UI_REVIEW_SIZE")??"").Split('x');
            return parts.Length==2 && int.TryParse(parts[index],out int value) && value>0?value:fallback;
        }
        /// <summary>Derrota pelo caminho real da simulação (golpe, consolação, eventos), só em perfil de revisão.</summary>
        static void Defeat(AutoBattleDriver driver,bool grantProgress)
        {
            if(string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("DW_UI_REVIEW_SAVE")))throw new Exception("A derrota de teste exige DW_UI_REVIEW_SAVE.");
            var sim=driver.Simulation;
            if(grantProgress)driver.Profile.HighestClearedStage=Math.Max(10,driver.Profile.HighestClearedStage);
            for(int i=0;i<400 && sim.Enemies.Count==0;i++)sim.Step(.05f);
            var hits=(System.Collections.Generic.List<PendingHitSnapshot>)sim.GetType().GetField("pendingHits",Private).GetValue(sim);
            hits.Add(new PendingHitSnapshot{SourceEntityId=sim.Enemies[0].Id,Damage=1000000,TargetsPlayer=true});
            sim.Step(.05f);
            if(!sim.Run.IsPlayerDefeated)throw new Exception("Golpe de teste não derrotou a broca");
        }
        static void Require(bool condition,string message){if(!condition)throw new Exception(message);}
        static void Shot(string folder,string file){int s;ScreenCapture.CaptureScreenshot(Path.Combine(folder,file),int.TryParse(Environment.GetEnvironmentVariable("DW_UI_REVIEW_SUPERSIZE"),out s)&&s>1?s:1);}
        static void Call(PrototypeGameUI ui,string name,params object[] args)=>typeof(PrototypeGameUI).GetMethod(name,Private).Invoke(ui,args);
        static object Call2(PrototypeGameUI ui,string name,params object[] args)=>typeof(PrototypeGameUI).GetMethod(name,Private).Invoke(ui,args);
        static void Tick()
        {
            if(EditorApplication.timeSinceStartup>deadline){Finish(1,"Tempo esgotado");return;}
            if(EditorApplication.timeSinceStartup<next)return;
            int step=SessionState.GetInt(Key+"step",0);
            if(step==99){if(!EditorApplication.isPlaying)Finish(0,"Capturas e reinício após 10s verificados");return;}
            if(!EditorApplication.isPlaying)return;
            Application.runInBackground=true;
            EditorApplication.QueuePlayerLoopUpdate();
            var ui=UnityEngine.Object.FindFirstObjectByType<PrototypeGameUI>();
            if(ui==null || !(bool)typeof(PrototypeGameUI).GetField("startupComplete",Private).GetValue(ui))return;
            string folder=Environment.GetEnvironmentVariable("DW_UI_REVIEW_DIR");
            try
            {
                if(step==0){Call(ui,"BeginMining");Call(ui,"OpenTopMenu","perfil-info");}
                else if(step==1) Shot(folder,"perfil.png");
                else if(step==2) Call(ui,"OpenTopMenu","loja-cristais");
                else if(step==3) Shot(folder,"loja.png");
                else if(step==4) Call(ui,"OpenTopMenu","configuracoes");
                else if(step==5) Shot(folder,"configuracoes.png");
                else if(step==6) Call(ui,"CloseTopMenu");
                else if(step==7)
                {
                    Shot(folder,"hud.png");
                    // DW_UI_REVIEW_EXTRA=1 também captura Modos, Equipamentos e as quatro páginas da Oficina.
                    if(Environment.GetEnvironmentVariable("DW_UI_REVIEW_EXTRA")=="1"){SessionState.SetInt(Key+"step",20);next=EditorApplication.timeSinceStartup+1;return;}
                }
                else if(step>=20 && step<=46)
                {
                    var workshop=(CharacterWorkshopView)typeof(PrototypeGameUI).GetField("workshop",Private).GetValue(ui);
                    switch(step)
                    {
                        case 20: Call(ui,"SelectTab","MODOS"); break;
                        case 21: Shot(folder,"modos.png"); break;
                        case 22: Call(ui,"SelectTab","MINA"); Call(ui,"OpenEquipmentPage"); break;
                        case 23: Shot(folder,"equipamentos.png"); break;
                        case 24: Call(ui,"CloseTopMenu"); Call(ui,"OpenProgression"); break;
                        case 25: Shot(folder,"oficina-0.png"); break;
                        case 26: workshop.Show(1); break;
                        case 27: Shot(folder,"oficina-1.png"); break;
                        case 28: workshop.Show(2); break;
                        case 29: Shot(folder,"oficina-2.png"); break;
                        case 30: workshop.Show(3); break;
                        case 31: Shot(folder,"oficina-3.png"); break;
                        case 32: Call(ui,"CloseProgression"); break;
                        case 33: Call(ui,"OpenHelp"); break;
                        case 34: Shot(folder,"ajuda.png"); break;
                        case 35: ((UnityEngine.Component)typeof(PrototypeGameUI).GetField("helpPanel",Private).GetValue(ui)).gameObject.SetActive(false); Call(ui,"OpenAlbum",false); break;
                        case 36: Shot(folder,"album.png"); break;
                        case 37: ((UnityEngine.Component)typeof(PrototypeGameUI).GetField("albumPanel",Private).GetValue(ui)).gameObject.SetActive(false); Call(ui,"SelectTab","MINA"); break;
                        case 38: { var drv=UnityEngine.Object.FindFirstObjectByType<AutoBattleDriver>(); var sim=drv.Simulation; SessionState.SetInt(Key+"encounter",sim.Run.EncounterVersion); sim.Run.EncounterVersion=0; var st=sim.GetType(); st.GetMethod("SpawnEnemy",Private).Invoke(sim,new object[]{st.GetField("bossDefinition",Private).GetValue(sim),true}); next=EditorApplication.timeSinceStartup+.7; SessionState.SetInt(Key+"step",39); return; }
                        case 39: Shot(folder,"chefe.png"); break;
                        case 40: { var drv2=UnityEngine.Object.FindFirstObjectByType<AutoBattleDriver>(); drv2.Simulation.Run.EncounterVersion=SessionState.GetInt(Key+"encounter",drv2.Simulation.Run.EncounterVersion); }
                            Call(ui,"ClearBanners"); Call(ui,"QueueBanner","FASE CONCLUÍDA!","+120 ouro  •  Próxima: Capítulo 2 • Fase 1",new Color(1f,.72f,.08f),1.5f,Call2(ui,"SpriteFor","coin"),null); next=EditorApplication.timeSinceStartup+.6; SessionState.SetInt(Key+"step",41); return;
                        case 41: Shot(folder,"vitoria.png"); break;
                        case 42: Call(ui,"ClearBanners"); Call(ui,"QueueBanner","NOVA BROCA!","Broca Rebite liberada. Equipe na Oficina → Brocas.",new Color(0f,.96f,.83f),2.4f,Call2(ui,"SpriteFor","drill"),new Color(1f,.87f,.68f)); next=EditorApplication.timeSinceStartup+.6; SessionState.SetInt(Key+"step",43); return;
                        case 43: Shot(folder,"broca.png"); break;
                        case 44: Call(ui,"ClearBanners"); break;
                        case 45: break;
                        case 46: SessionState.SetInt(Key+"step",8); next=EditorApplication.timeSinceStartup+1; return;
                    }
                }
                else if(step==8)
                {
                    var driver=UnityEngine.Object.FindFirstObjectByType<AutoBattleDriver>();
                    driver.SetAutoAttackEnabled(false);
                    int gold=driver.Profile.Gold;
                    Defeat(driver,true);
                    Require(driver.Simulation.LastDefeatGold>0 && driver.Profile.Gold>=gold+driver.Simulation.LastDefeatGold,"Consolação não creditada");
                }
                else if(step==9){Shot(folder,"derrota.png");SessionState.SetInt(Key+"step",60);next=EditorApplication.timeSinceStartup+1;return;}
                else if(step>=60 && step<=65)
                {
                    var driver=UnityEngine.Object.FindFirstObjectByType<AutoBattleDriver>();
                    var popup=(Component)typeof(PrototypeGameUI).GetField("defeatPopup",Private).GetValue(ui);
                    // Oficina aberta por mais tempo que a contagem: o popup precisa esperar o jogador.
                    if(step==60){Call(ui,"OpenWorkshopFromDefeat",3);SessionState.SetInt(Key+"step",61);next=EditorApplication.timeSinceStartup+11;return;}
                    if(step==61){Shot(folder,"derrota-brocas.png");}
                    if(step==62){Call(ui,"CloseProgression");}
                    if(step==63)
                    {
                        Require(driver.Simulation.Run.IsPlayerDefeated && popup.gameObject.activeInHierarchy,"Popup de derrota sumiu ao voltar da Oficina");
                        Shot(folder,"derrota-volta.png");
                    }
                    if(step==64)
                    {
                        Call(ui,"LeaveDefeat",driver.TryStartTraining());
                        Require(driver.Simulation.IsActive && driver.Simulation.Run.IsTraining && !popup.gameObject.activeSelf,"Treinar não saiu da derrota");
                        Require(!driver.Simulation.AutoAttackEnabled,"AUTO religou sozinho");
                        driver.SetAutoAttackEnabled(true);
                        Defeat(driver,false);
                        Require(driver.Simulation.LastDefeatGold==0,"Treino pagou consolação");
                    }
                    if(step==65){Shot(folder,"derrota-treino.png");SessionState.SetInt(Key+"step",10);next=EditorApplication.timeSinceStartup+11;return;}
                }
                else if(step==10)
                {
                    var driver=UnityEngine.Object.FindFirstObjectByType<AutoBattleDriver>();
                    if(driver.Simulation.Run.IsPlayerDefeated)throw new Exception("Derrota não reiniciou após 10 segundos");
                    foreach(string name in new[]{"perfil","loja","configuracoes","hud","derrota"})if(!File.Exists(Path.Combine(folder,name+".png")))throw new Exception("Captura ausente: "+name);
                    SessionState.SetInt(Key+"step",99);EditorApplication.isPlaying=false;return;
                }
                SessionState.SetInt(Key+"step",step+1);next=EditorApplication.timeSinceStartup+1;
            }
            catch(Exception e){Finish(1,e.ToString());}
        }
                static void Finish(int code,string message)
        {
            EditorApplication.update-=Tick;
            SessionState.SetBool(Key+"active",false);
            Debug.Log("[UIReview] "+message);
#if UNITY_ANDROID
            if(code==0 && Environment.GetEnvironmentVariable("DW_UI_REVIEW_BUILD")=="1"){ApplicationIconSetup.BuildApk();return;}
#endif
            EditorApplication.Exit(code);
        }
    }
}
#endif
