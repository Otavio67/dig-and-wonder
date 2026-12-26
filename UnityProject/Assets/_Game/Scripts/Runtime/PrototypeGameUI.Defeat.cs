using System;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DigAndWonder
{
    public sealed partial class PrototypeGameUI
    {
        private Texture2D roundPowerTexture;
        private RectTransform defeatPopup;
        private TextMeshProUGUI defeatCountdown;
        private TextMeshProUGUI defeatAdvice;
        private float defeatRemaining;
        private bool defeatHold;
        private int defeatAdviceGold;

        private void BuildRoundPowerSkin()
        {
            const int size=128;
            roundPowerTexture=new Texture2D(size,size,TextureFormat.RGBA32,false);
            var pixels=new Color32[size*size];
            for(int y=0;y<size;y++) for(int x=0;x<size;x++)
            {
                double dx=x-63.5,dy=y-63.5,r=Math.Sqrt(dx*dx+dy*dy);
                Color32 c=r>62?new Color32(0,0,0,0):r>56?new Color32(12,24,38,255):r>49?new Color32(180,204,209,255):r>45?new Color32(15,28,42,255):new Color32(255,255,255,255);
                pixels[y*size+x]=c;
            }
            roundPowerTexture.SetPixels32(pixels);roundPowerTexture.Apply();
            Sprite sprite=Sprite.Create(roundPowerTexture,new Rect(0,0,size,size),new Vector2(.5f,.5f),100);
            uiAssetSprites["power_round"]=sprite;
        }

        private void OpenDefeatPopup()
        {
            if(defeatPopup!=null && defeatPopup.gameObject.activeSelf)return;
            if(defeatPopup!=null)Destroy(defeatPopup.gameObject);
            defeatRemaining=10;defeatHold=false;
            defeatPopup=MakePanel("Defeat popup",combatRoot,new Color(.015f,.025f,.05f,.90f),Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero);
            RectTransform card=MakeArtPanel("Defeat summary",defeatPopup,Color.white,"menu_background",.055f,.13f,.945f,.87f);
            TextMeshProUGUI title=MakeLabel("Defeat title",card,"BROCA AVARIADA!",48,Gold,new Vector2(.09f,.85f),new Vector2(.91f,.94f),TextAlignmentOptions.Center);
            if(startFont!=null)title.font=startFont;title.outlineWidth=.10f;title.outlineColor=Ink;
            var run=driver.Simulation.Run;
            CharacterCombatData used=Array.Find(driver.CharacterCatalog,item=>item.Id==driver.Simulation.ActiveCharacterId);
            Image portrait=MakeIconSprite(card,FindResourceSprite("Art/Drill/drill_pioneira","action_03"),.33f,.735f,.67f,.85f,
                used==null?Color.white:new Color(used.TintR,used.TintG,used.TintB));
            // O quadro tem um triângulo solto à esquerda; o preenchimento a partir da direita o recorta.
            portrait.type=Image.Type.Filled;portrait.fillMethod=Image.FillMethod.Horizontal;
            portrait.fillOrigin=(int)Image.OriginHorizontal.Right;portrait.fillAmount=.90f;
            int seconds=(int)run.ElapsedSeconds;
            string[] names={"TEMPO","TIROS","DERROTADOS","ONDAS"};
            string[] values={(seconds/60).ToString("00")+":"+(seconds%60).ToString("00"),run.ShotsFired.ToString(),run.EnemiesDefeated.ToString(),run.WavesCleared.ToString()};
            string[] icons={"stat_time","stat_projectile","stat_enemy","stat_waves"};
            for(int i=0;i<4;i++)
            {
                float x=.075f+(i%2)*.435f,y=i<2?.60f:.46f;
                RectTransform stat=MakeArtPanel("Statistic "+names[i],card,Color.white,"defeat_stat_card_v3",x,y,x+.415f,y+.13f);
                stat.GetComponent<Image>().preserveAspect=true;
                MakeIcon(stat,icons[i],.085f,.12f,.405f,.88f,Color.white);
                TextMeshProUGUI statName=MakeLabel("Stat name",stat,names[i],22,Gold,new Vector2(.43f,.58f),new Vector2(.95f,.82f),TextAlignmentOptions.Left);
                statName.textWrappingMode=TextWrappingModes.NoWrap;
                MakeLabel("Stat value",stat,values[i],46,Cream,new Vector2(.45f,.18f),new Vector2(.94f,.57f),TextAlignmentOptions.Left);
            }
            DefeatPlate(card,.15f,.368f,.85f,.452f);
            defeatAdvice=MakeLabel("Defeat advice",card,"",26,Cream,new Vector2(.17f,.372f),new Vector2(.83f,.448f),TextAlignmentOptions.Center);
            RefreshDefeatAdvice();
            RectTransform revive=MakeArtActionButton("Continue with ad",card,"CONTINUAR\nAnúncio em breve",22,.07f,.248f,.37f,.347f,()=>{},"hud_panel");
            revive.GetComponent<Button>().interactable=false;
            revive.GetComponent<Image>().color=new Color(.18f,.23f,.29f);
            MakeArtActionButton("Accept defeat",card,"TENTAR DE NOVO",30,.40f,.24f,.93f,.355f,RestartAfterDefeat,"hud_panel");
            // Saídas reais da derrota: fortalecer, trocar de broca ou treinar. Abrir a oficina suspende a contagem.
            DefeatOption(card,"MELHORAR",.07f,()=>OpenWorkshopFromDefeat(0),true);
            DefeatOption(card,"TROCAR\nBROCA",.36f,()=>OpenWorkshopFromDefeat(3),driver.Profile.Characters.Count>1,driver.HasBetterCharacter);
            bool canReturn=run.IsTraining && driver.Profile.HighestClearedStage<driver.Economy.MaximumStage;
            DefeatOption(card,canReturn?"VOLTAR À\nCAMPANHA":"TREINAR",.65f,()=>LeaveDefeat(canReturn?driver.TryReturnToCampaign():driver.TryStartTraining()),canReturn || driver.Profile.HighestClearedStage>0);
            DefeatPlate(card,.17f,.045f,.83f,.10f);
            defeatCountdown=MakeLabel("Defeat timer",card,"",24,Gold,new Vector2(.18f,.047f),new Vector2(.82f,.098f),TextAlignmentOptions.Center);
            UiTypography.Normalize(defeatPopup, hudFont, labelFont);
            UiPressFeedback.AttachAll(defeatPopup);
            // Um toque fora dos botões suspende a contagem (adicionado depois para a janela não afundar ao toque).
            Button hold=defeatPopup.gameObject.AddComponent<Button>();
            hold.transition=Selectable.Transition.None;
            hold.onClick.AddListener(()=>defeatHold=true);
            defeatPopup.SetAsLastSibling();
            card.localScale=new Vector3(.90f,.90f,1);
            card.DOScale(1,.22f).SetEase(Ease.OutBack);
        }

        private void UpdateDefeatPopup()
        {
            if(defeatPopup==null || !defeatPopup.gameObject.activeSelf)return;
            if(driver.IsSaveBlocked){defeatCountdown.text="Não foi possível salvar. Seu progresso está preservado.";return;}
            if(driver.Profile.Gold!=defeatAdviceGold)RefreshDefeatAdvice();
            if(defeatHold){defeatCountdown.text="Toque em TENTAR DE NOVO quando quiser";return;}
            defeatRemaining=Math.Max(0,defeatRemaining-Time.unscaledDeltaTime);
            defeatCountdown.text="Reiniciando em "+Mathf.CeilToInt(defeatRemaining)+"s";
            if(defeatRemaining<=0)RestartAfterDefeat();
        }

        private void RefreshDefeatAdvice()
        {
            defeatAdviceGold=driver.Profile.Gold;
            // Uma frase por linha, para não encostar nas ferragens do fundo.
            string better=driver.HasBetterCharacter?Array.Find(driver.CharacterCatalog,item=>item.Id==driver.BestCharacterId)?.DisplayName:null;
            defeatAdvice.text=GameplayHudModel.DefeatAdvice(driver.Simulation,better).Replace(". ",".\n");
        }

        /// <summary>Fundo escuro que mantém o texto legível sobre o cenário ilustrado.</summary>
        private void DefeatPlate(RectTransform card,float left,float bottom,float right,float top)
            => MakeArtPanel("Defeat plate",card,new Color(.025f,.07f,.12f,.92f),"hud_panel",left,bottom,right,top);

        private void DefeatOption(RectTransform card,string text,float left,UnityEngine.Events.UnityAction action,bool available,bool highlight=false)
        {
            RectTransform option=MakeArtActionButton("Defeat option",card,text,23,left,.12f,left+.28f,.23f,action,"hud_panel");
            Image face=option.GetComponent<Image>();
            if(uiAssetSprites.TryGetValue(highlight?"skin_action":"skin_tab",out Sprite skin)){face.sprite=skin;face.type=Image.Type.Sliced;face.preserveAspect=false;}
            face.color=available?Color.white:new Color(.45f,.5f,.55f);
            option.GetComponent<Button>().interactable=available;
        }

        private void OpenWorkshopFromDefeat(int tab)
        {
            defeatHold=true;
            OpenProgression();
            workshop.Show(tab);
        }

        private void RestartAfterDefeat()
        {
            if(driver.IsSaveBlocked)return;
            driver.SetMenuPaused(false);
            LeaveDefeat(driver.TryStartNewGame());
        }

        /// <summary>Fecha o popup só se a nova tentativa realmente começou.</summary>
        private void LeaveDefeat(bool started)
        {
            if(!started)return;
            defeatPopup.gameObject.SetActive(false);
            EnterGame(false);
        }
    }
}
