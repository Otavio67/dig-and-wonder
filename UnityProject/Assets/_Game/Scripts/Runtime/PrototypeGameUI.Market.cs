using System.Collections;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DigAndWonder
{
    public sealed partial class PrototypeGameUI
    {
        private bool openingStoreChest, storeChestSkipped;
        private Sprite storeGlow;

        /// <summary>Brilho circular com queda suave até a borda; a textura é criada uma única vez.</summary>
        private Sprite StoreGlow()
        {
            if(storeGlow!=null)return storeGlow;
            const int size=128;
            var texture=new Texture2D(size,size,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp};
            var pixels=new Color32[size*size];
            float half=(size-1)*.5f;
            for(int y=0;y<size;y++)
                for(int x=0;x<size;x++)
                {
                    float fade=Mathf.Clamp01(1f-Mathf.Sqrt((x-half)*(x-half)+(y-half)*(y-half))/half);
                    pixels[y*size+x]=new Color32(255,255,255,(byte)(255f*fade*fade*(3f-2f*fade)));
                }
            texture.SetPixels32(pixels);texture.Apply();
            return storeGlow=Sprite.Create(texture,new Rect(0,0,size,size),new Vector2(.5f,.5f),100);
        }

        private static void PlaceAt(RectTransform rect,float anchorX,float anchorY,float x,float width,float height)
        {
            rect.anchorMin=rect.anchorMax=new Vector2(anchorX,anchorY);
            rect.anchoredPosition=new Vector2(x,0);
            rect.sizeDelta=new Vector2(width,height);
        }

        /// <summary>Ícone e valor centralizados como um conjunto, sobre uma placa do tamanho do conteúdo.</summary>
        private TextMeshProUGUI RewardPill(string icon,string finalText,int size,Color color,float anchorY)
        {
            const float iconSize=72f,gap=14f;
            RectTransform plate=TopPlate(.5f,anchorY,.5f,anchorY);
            TextMeshProUGUI value=TopText(finalText,.5f,anchorY,.5f,anchorY,size);
            if(startFont!=null)value.font=startFont;
            value.color=color;value.alignment=TextAlignmentOptions.Center;
            value.enableAutoSizing=false;value.fontSize=size;value.textWrappingMode=TextWrappingModes.NoWrap;
            float width=value.GetPreferredValues(finalText).x+8f,total=iconSize+gap+width;
            PlaceAt(plate,.5f,anchorY,0,total+72f,iconSize+24f);
            PlaceAt(value.rectTransform,.5f,anchorY,(total-width)*.5f,width,iconSize);
            Image image=MakeIcon(topContent,icon,.5f,anchorY,.5f,anchorY,Color.white);
            PlaceAt(image.rectTransform,.5f,anchorY,(iconSize-total)*.5f,iconSize,iconSize);
            return value;
        }

        /// <summary>Moeda que sobe, cai e some.</summary>
        private void TossCoin(float side,float rise,float delay)
        {
            Image coin=MakeIcon(topContent,"gold_coin",.45f,.57f,.55f,.65f,Color.white);
            RectTransform rect=coin.rectTransform;
            coin.enabled=false;
            DOVirtual.Float(0f,1f,.7f,t=>
                {
                    if(rect==null)return;
                    coin.enabled=true;
                    rect.anchoredPosition=new Vector2(side*t,rise*4f*t*(1f-t)-220f*t*t);
                    coin.color=new Color(1,1,1,Mathf.Clamp01((1f-t)*2.5f));
                })
                .SetDelay(delay).SetEase(Ease.Linear).SetUpdate(true).SetLink(coin.gameObject)
                .OnComplete(()=>{if(coin!=null)coin.enabled=false;});
        }

        private void StoreCard(string title,string detail,string icon,string price,float x0,float y0,float x1,float y1,UnityEngine.Events.UnityAction action)
        {
            bool soon=action==null;
            RectTransform card=MakeArtPanel(title,topContent,Color.white,"offer_frame",x0,y0,x1,y1);
            TextMeshProUGUI heading=MakeLabel("Offer title",card,title,28,Gold,new Vector2(.19f,.69f),new Vector2(.81f,.84f),TextAlignmentOptions.Center);
            if(startFont!=null)heading.font=startFont;heading.outlineWidth=.07f;heading.outlineColor=Ink;
            heading.fontSizeMin=20;heading.textWrappingMode=TextWrappingModes.Normal;

            Image product=MakeIcon(card,ProductArtFor(title,icon),.20f,.43f,.80f,.69f,soon?new Color(1,1,1,.45f):Color.white);
            if(!soon)product.transform.DOScale(1.035f,1.8f).SetLoops(-1,LoopType.Yoyo).SetEase(Ease.InOutSine).SetUpdate(true).SetLink(product.gameObject);
            if(!string.IsNullOrEmpty(detail))MakeLabel("Offer detail",card,detail,22,Cream,new Vector2(.19f,.315f),new Vector2(.81f,.42f),TextAlignmentOptions.Center);
            if(soon)
            {
                // Oferta que ainda não existe: etiqueta parada, sem botão e sem preço.
                RectTransform tag=MakeArtPanel("Offer soon",card,new Color(.03f,.08f,.11f,.90f),"hud_panel",.22f,.19f,.78f,.31f);
                MakeLabel("Soon",tag,price,24,Dim,new Vector2(.08f,.10f),new Vector2(.92f,.90f),TextAlignmentOptions.Center);
                return;
            }
            // Ação acima do aro inferior do cartão; antes o texto ficava sobre a borda dourada.
            MakeArtActionButton("Offer action",card,price,price=="MELHORAR"?22:26,.13f,.155f,.87f,.305f,action,"hud_panel");
        }

        /// <summary>Chapa escura que separa o texto dos canos da ilustração.</summary>
        private RectTransform TopPlate(float x0,float y0,float x1,float y1)
            => MakeArtPanel("Text plate",topContent,new Color(.03f,.08f,.11f,.86f),"hud_panel",x0,y0,x1,y1);

        private void StoreMessage(string message)
        {
            ShowTopPage(topPage);
            RectTransform plate=MakeArtPanel("Store message",topContent,new Color(.03f,.08f,.11f,.98f),"hud_panel",.10f,.31f,.90f,.38f);
            TextMeshProUGUI label=MakeLabel("Store message text",plate,message,26,Gold,new Vector2(.06f,.08f),new Vector2(.94f,.92f),TextAlignmentOptions.Center);
            UiTypography.Normalize(plate,hudFont,labelFont);
            label.raycastTarget=false;
            GameObject target=plate.gameObject;
            DOVirtual.DelayedCall(3f,()=>{if(target!=null)Destroy(target);},true).SetLink(target);
        }

        private static Color RarityColor(string rarity)
        {
            if(rarity=="Raro")return Cyan;
            if(rarity=="Épico")return new Color(.76f,.52f,1f);
            if(rarity=="Lendário")return Gold;
            return Cream;
        }

        private void ShowChestOdds()
        {
            ClearTopContent();
            TopPlate(.08f,.80f,.92f,.90f);
            TextMeshProUGUI title=TopText("RECOMPENSAS E CHANCES",.12f,.815f,.88f,.885f,30);
            title.alignment=TextAlignmentOptions.Center;title.color=Gold;
            int row=0;
            foreach(ChestRewardRule rule in driver.Economy.ChestRewards)
            {
                float y=.65f-row++*.14f;
                RectTransform line=MakeArtPanel("Odds row",topContent,new Color(.03f,.08f,.11f,.90f),"hud_panel",.03f,y,.97f,y+.12f);
                OddsCell(line,rule.Name.ToUpperInvariant(),RarityColor(rule.Name),.06f,.36f,TextAlignmentOptions.Left);
                OddsCell(line,(rule.Weight/100f).ToString("0.##")+"%",Cream,.37f,.52f,TextAlignmentOptions.Right);
                OddsCell(line,"OURO ×"+rule.GoldMultiplier,Gold,.55f,.74f,TextAlignmentOptions.Right);
                OddsCell(line,rule.Crystals+" cristais",Cream,.75f,.94f,TextAlignmentOptions.Right);
            }
            TopButton("VOLTAR",.20f,.03f,.80f,.13f,()=>ShowTopPage(topPage));
            UiTypography.Normalize(topContent, hudFont, labelFont);
            UiPressFeedback.AttachAll(topContent);
        }

        private void OddsCell(RectTransform row,string text,Color color,float x0,float x1,TextAlignmentOptions alignment)
        {
            TextMeshProUGUI cell=MakeLabel("Odds cell",row,text,24,color,new Vector2(x0,.15f),new Vector2(x1,.85f),alignment);
            cell.textWrappingMode=TextWrappingModes.NoWrap;
        }

        private void OpenStoreChest(bool crystal)
        {
            if(openingStoreChest)return;
            ChestOpening reward;
            bool ok=crystal?driver.TryPurchaseCrystalChest(out reward):driver.TryOpenChest(out reward);
            if(!ok){StoreMessage(crystal?"Cristais insuficientes ou carteira cheia.":"Você precisa de um baú e uma chave.");return;}
            StartCoroutine(RevealStoreChest(reward,crystal));
        }

        /// <summary>Espera em tempo real; termina antes com um toque ou se a tela for fechada.</summary>
        private IEnumerator StoreWait(GameObject screen,float seconds)
        {
            for(float t=0;t<seconds && !storeChestSkipped && screen!=null && screen.activeInHierarchy;t+=Time.unscaledDeltaTime)
                yield return null;
        }

        private IEnumerator RevealStoreChest(ChestOpening reward,bool crystal)
        {
            openingStoreChest=true;
            storeChestSkipped=false;
            ClearTopContent();
            Color color=RarityColor(reward.Rarity);
            bool great=reward.Rarity=="Épico" || reward.Rarity=="Lendário";
            Image chest=MakeIcon(topContent,"product_chest",.20f,.34f,.80f,.74f,crystal?new Color(.75f,.85f,1f):Color.white);
            GameObject screen=chest.gameObject;
            TopPlate(.14f,.20f,.86f,.30f);
            TopText("ABRINDO SUPRIMENTOS...",.18f,.215f,.82f,.285f,30).alignment=TextAlignmentOptions.Center;
            RectTransform skip=MakePanel("Skip reveal",topContent,new Color(0,0,0,0),Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero);
            Button skipButton=skip.gameObject.AddComponent<Button>();
            skipButton.transition=Selectable.Transition.None;
            skipButton.onClick.AddListener(()=>storeChestSkipped=true);

            chest.rectTransform.anchoredPosition=new Vector2(0,520);
            chest.rectTransform.DOAnchorPos(Vector2.zero,.25f).SetEase(Ease.OutBounce).SetUpdate(true).SetLink(screen);
            yield return StoreWait(screen,.25f);
            float pulse=great?1f/3f:.2f;
            for(int i=1;i<=3 && !storeChestSkipped && screen!=null && screen.activeInHierarchy;i++)
            {
                chest.transform.DOPunchRotation(new Vector3(0,0,4f*i),pulse,14,1f).SetUpdate(true).SetLink(screen);
                chest.transform.DOPunchScale(new Vector3(.05f*i,.05f*i,0),pulse,8,.6f).SetUpdate(true).SetLink(screen);
                yield return StoreWait(screen,pulse);
            }
            // Brilho radial que nasce no baú e cresce; nunca um quadro inteiro de cor.
            int flashes=reward.Rarity=="Lendário"?2:1;
            for(int i=0;i<flashes && !storeChestSkipped && screen!=null && screen.activeInHierarchy;i++)
            {
                Image glow=MakeIconSprite(topContent,StoreGlow(),.5f,.54f,.5f,.54f,new Color(color.r,color.g,color.b,.75f));
                RectTransform flash=glow.rectTransform;
                PlaceAt(flash,.5f,.54f,0,900f,900f);
                flash.localScale=new Vector3(.3f,.3f,1f);
                flash.DOScale(1.7f,.3f).SetEase(Ease.OutCubic).SetUpdate(true).SetLink(flash.gameObject);
                glow.DOFade(0f,.3f).SetEase(Ease.InQuad).SetUpdate(true).SetLink(flash.gameObject);
                yield return StoreWait(screen,.12f);
                chest.enabled=false;
                yield return StoreWait(screen,.18f);
                flash.gameObject.SetActive(false);
            }
            // Loja fechada no meio: o prêmio já foi concedido, só libera a próxima abertura.
            if(screen!=null && screen.activeInHierarchy)ShowChestResult(reward,crystal);
            openingStoreChest=false;
        }

        private void ShowChestResult(ChestOpening reward,bool crystal)
        {
            bool animate=!storeChestSkipped;
            GameAudio.Play(GameSound.Bau);
            ClearTopContent();
            Color color=RarityColor(reward.Rarity);
            int tier=reward.Rarity=="Lendário"?3:reward.Rarity=="Épico"?2:reward.Rarity=="Raro"?1:0;
            RectTransform namePlate=TopPlate(.5f,.89f,.5f,.89f);
            TextMeshProUGUI name=TopText(reward.Rarity.ToUpperInvariant(),.12f,.84f,.88f,.94f,48);
            name.alignment=TextAlignmentOptions.Center;name.color=color;
            if(startFont!=null)name.font=startFont;name.outlineWidth=.14f;name.outlineColor=Ink;
            PlaceAt(namePlate,.5f,.89f,0,name.GetPreferredValues(name.text).x+110f,104f);

            if(animate)
            {
                int coins=8+tier*2;
                for(int i=0;i<coins;i++)
                {
                    float spread=i/(coins-1f)*2f-1f;
                    TossCoin(spread*(330f+tier*20f),300f-Mathf.Abs(spread)*110f+(i%2)*60f,i*.012f);
                }
            }
            float half=.14f+tier*.025f;
            Image prize=MakeIcon(topContent,"gold_coin",.5f-half,.61f-half*.6f,.5f+half,.61f+half*.6f,Color.white);
            if(animate){prize.transform.localScale=Vector3.zero;prize.transform.DOScale(1f,.3f).SetEase(Ease.OutBack).SetUpdate(true).SetLink(prize.gameObject);}

            TextMeshProUGUI gold=RewardPill("gold_coin","+"+GameplayHudModel.Number(reward.Gold),44,Gold,.39f);
            if(animate)
            {
                gold.text="+0";
                DOVirtual.Float(0f,reward.Gold,.6f,value=>{if(gold!=null)gold.text="+"+GameplayHudModel.Number(Mathf.RoundToInt(value));})
                    .SetUpdate(true).SetLink(gold.gameObject);
            }
            if(reward.Crystals>0)RewardPill("crystal","+"+GameplayHudModel.Number(reward.Crystals),36,Cyan,.29f);

            int cost=driver.Economy.GoldPackCrystalCost;
            int left=Mathf.Min(driver.Profile.Chests,driver.Profile.Keys);
            bool again=crystal?driver.Profile.Crystals>=cost:left>0;
            if(again)
            {
                RectTransform another=MakeArtActionButton("Open another",topContent,crystal?"ABRIR OUTRO  "+cost:"ABRIR OUTRO ("+left+")",28,
                    .04f,.07f,.55f,.18f,()=>OpenStoreChest(crystal),"hud_panel");
                InsetButtonLabel(another,crystal?.22f:.10f,.90f);
                if(crystal)MakeIcon(another,"crystal",.08f,.24f,.22f,.76f,Color.white);
                TopButton("RECEBIDO",.58f,.07f,.96f,.18f,()=>ShowTopPage(topPage));
            }
            else TopButton("RECEBIDO",.20f,.07f,.80f,.18f,()=>ShowTopPage(topPage));
            UiTypography.Normalize(topContent, hudFont, labelFont);
            UiPressFeedback.AttachAll(topContent);
        }

        private static void InsetButtonLabel(RectTransform button,float left,float right)
        {
            var label=(RectTransform)button.GetComponentInChildren<TextMeshProUGUI>().transform;
            label.anchorMin=new Vector2(left,.14f);
            label.anchorMax=new Vector2(right,.86f);
        }

        private void OpenEquipmentPage() => OpenTopMenu("equipamentos");

        private void ShowEquipmentPage()
        {
            topTitle.text="EQUIPAMENTOS";
            IdleCombatSimulation sim=driver.Simulation;
            CharacterCombatData character=driver.EquippedCharacter;
            string[] names={"CHASSI","MOTOR","NÚCLEO","BROCA"};
            string[] icons={"chassis","motor","core","drill"};
            string[] details=sim==null?new[]{"","","",""}:new[]
            {
                GameplayHudModel.UpgradeValue(UpgradeKind.Health,sim,character),
                GameplayHudModel.Number(sim.BasicHitsPerSecond)+" golpes por segundo",
                GameplayHudModel.UpgradeValue(UpgradeKind.Special,sim,character),
                GameplayHudModel.Number(GameplayHudModel.ShotDamage(sim,character))+" de dano por tiro"
            };
            for(int i=0;i<4;i++)
            {
                float x=.05f+(i%2)*.46f,y=i<2?.51f:.15f;
                StoreCard(names[i],details[i],icons[i],"MELHORAR",x,y,x+.44f,y+.34f,
                    ()=>{topModal.gameObject.SetActive(false);OpenProgression();workshop.Show(0);});
            }
            // Rodapé em faixa escura: o texto não fica mais sobre as pedras da ilustração.
            TopPlate(.04f,.01f,.96f,.13f);
            TopText("A troca de peças ainda não existe. Os valores vêm das suas melhorias e da broca em uso.",.12f,.02f,.88f,.12f,22).alignment=TextAlignmentOptions.Center;
        }
    }
}
