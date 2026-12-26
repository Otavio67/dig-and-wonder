using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DigAndWonder
{
    public sealed partial class CharacterWorkshopView
    {
        private const float PagerSpace = 84f;
        private Image[] arsenalArt;
        private Image[] arsenalLocks;
        private Outline[] arsenalEdges;
        private Outline[] arsenalSelection;
        private TextMeshProUGUI[] arsenalState;
        private TextMeshProUGUI[] arsenalBest;

        private void ApplyPageLayout(int index)
        {
            string[] showcaseNames={"Character showcase","Character XP track","Combat cartridge"};
            foreach(string name in showcaseNames)
            {
                Transform item=root.Find(name);
                if(item!=null)item.gameObject.SetActive(index==0);
            }
            foreach(RectTransform pane in panes)
            {
                if(pane==null)continue;
                pane.anchorMin=new Vector2(.04f,.218f);
                // Poderes, Melhorias e Brocas sobem até logo abaixo do cabeçalho.
                pane.anchorMax=new Vector2(.96f,index==0?.464f:index==1||index==3||index==4?.868f:.86f);
                pane.offsetMin=Vector2.zero;pane.offsetMax=Vector2.zero;
            }
            if(index==0||index==4)LayoutUpgradeRows(index==4);
            if(panes[index]!=null)
            {
                DOTween.Kill(panes[index]);
                panes[index].localScale=new Vector3(.97f,.97f,1);
                panes[index].DOScale(1,.18f).SetEase(Ease.OutCubic);
            }
        }

        // As mesmas duas linhas servem à Oficina (faixa curta) e à página Melhorias (tela inteira, como Poderes).
        private void LayoutUpgradeRows(bool fullPage)
        {
            RectTransform page=panes[4];
            float y=fullPage?1f:.875f,above=fullPage?0f:36f;
            foreach(RectTransform rect in new[]{(RectTransform)page.Find("Previous page"),(RectTransform)page.Find("Next page"),upgradePageLabel.rectTransform})
            {
                rect.anchorMin=new Vector2(rect.anchorMin.x,y);rect.anchorMax=new Vector2(rect.anchorMax.x,y);
                rect.offsetMin=new Vector2(0f,above-72f);rect.offsetMax=new Vector2(0f,above);
            }
            Image[] icons={attackIcon,healthIcon};
            TextMeshProUGUI[] values={attackValue,healthValue};
            Button[] buttons={attackButton,healthButton};
            for(int i=0;i<2;i++)
            {
                var row=(RectTransform)icons[i].transform.parent;
                Place(row,0f,fullPage?(i==0?.508f:0f):(i==0?.37f:.005f),1f,fullPage?(i==0?1f:.492f):(i==0?.73f:.365f));
                // O espaço das setas sai por igual das duas linhas.
                if(fullPage){row.offsetMin=new Vector2(0f,i==0?-PagerSpace*.5f:0f);row.offsetMax=new Vector2(0f,i==0?-PagerSpace:-PagerSpace*.5f);}
                Place(icons[i].rectTransform,.025f,fullPage?.50f:.13f,fullPage?.205f:.17f,fullPage?.90f:.87f);
                Place(values[i].rectTransform,fullPage?.24f:.19f,fullPage?.42f:.04f,fullPage?.96f:.57f,fullPage?.94f:.96f);
                values[i].fontSizeMax=values[i].fontSize=fullPage?32f:27f;
                Place((RectTransform)buttons[i].transform,fullPage?.22f:.60f,fullPage?.09f:.14f,fullPage?.78f:.97f,fullPage?.36f:.86f);
            }
        }

        private static void Place(RectTransform rect,float x0,float y0,float x1,float y1)
        {
            rect.anchorMin=new Vector2(x0,y0);rect.anchorMax=new Vector2(x1,y1);
            rect.offsetMin=rect.offsetMax=Vector2.zero;
        }

        // Cartões da garagem mostram a própria broca (folha da Pioneira tingida com a cor de identificação).
        // Bloqueadas aparecem como silhueta escura com cadeado; a equipada recebe borda ciano.
        private void BuildArsenalGrid()
        {
            RectTransform pane=panes[3];
            int count=driver.CharacterCatalog.Length;
            arsenalArt=new Image[count];arsenalLocks=new Image[count];arsenalEdges=new Outline[count];
            arsenalSelection=new Outline[count];arsenalState=new TextMeshProUGUI[count];arsenalBest=new TextMeshProUGUI[count];
            Sprite drillSprite=null;
            foreach(Sprite sprite in Resources.LoadAll<Sprite>("Art/Drill/drill_pioneira"))
                if(sprite!=null&&sprite.name=="idle_00"){drillSprite=sprite;break;}
            // A grade vai do pé da página (junto à faixa de status) até o cartão.
            int rows=Mathf.Max(1,(count+3)/4);
            float rowHeight=.545f/rows;
            for(int i=0;i<count;i++)
            {
                int index=i;
                CharacterCombatData data=driver.CharacterCatalog[i];
                float x=.02f+(i%4)*.245f;
                float y=(rows-1-i/4)*rowHeight;
                RectTransform card=Plate("Arsenal "+data.Id,pane,new Color(.07f,.15f,.21f,.96f),x,y,x+.23f,y+rowHeight-.01f);
                // A faixa de cima é dos selos: eles não cobrem a broca.
                RectTransform artRegion=Region("Arsenal art",card,.10f,.23f,.90f,.77f);
                Image art=artRegion.gameObject.AddComponent<Image>();
                art.sprite=drillSprite!=null?drillSprite:SpriteFor("hud_drill");
                art.preserveAspect=true;art.raycastTarget=false;
                arsenalArt[i]=art;
                Label(card,data.DisplayName.Replace("Broca ",""),22,Cream,.04f,.02f,.96f,.23f,false);
                arsenalLocks[i]=Icon(card,"lock",.72f,.25f,.97f,.54f);
                arsenalState[i]=Badge(card,"State badge");
                arsenalBest[i]=Badge(card,"Best badge");
                Outline edge=card.gameObject.AddComponent<Outline>();
                edge.effectDistance=new Vector2(3f,-3f);
                arsenalEdges[i]=edge;
                Outline selection=card.gameObject.AddComponent<Outline>();
                selection.effectDistance=new Vector2(6f,-6f);
                arsenalSelection[i]=selection;
                card.GetComponent<Image>().raycastTarget=true;
                Button button=card.gameObject.AddComponent<Button>();
                button.targetGraphic=card.GetComponent<Image>();
                button.onClick.AddListener(()=>{garageIndex=index;ShowDefaultStatus();Refresh();});
            }
            RefreshArsenal();
        }

        private TextMeshProUGUI Badge(RectTransform card,string name)
        {
            RectTransform plate=Plate(name,card,new Color(.02f,.06f,.09f,.96f),.03f,.78f,.97f,.99f);
            TextMeshProUGUI label=Label(plate,"",17,Cream,.03f,.04f,.97f,.96f,true);
            label.textWrappingMode=TextWrappingModes.NoWrap;
            return label;
        }

        private static void SetBadge(TextMeshProUGUI label,string text,Color color,float left,float right)
        {
            RectTransform plate=(RectTransform)label.transform.parent;
            plate.gameObject.SetActive(text!=null);
            if(text==null)return;
            plate.anchorMin=new Vector2(left,plate.anchorMin.y);
            plate.anchorMax=new Vector2(right,plate.anchorMax.y);
            label.text=text;label.color=color;
        }

        private void RefreshArsenal()
        {
            if(arsenalArt==null||driver.Profile==null)return;
            for(int i=0;i<arsenalArt.Length;i++)
            {
                CharacterCombatData data=driver.CharacterCatalog[i];
                bool owned=CharacterProgression.Find(driver.Profile,data.Id)!=null;
                bool equipped=driver.Profile.EquippedCharacterId==data.Id;
                bool selected=driver.CharacterCatalog.Length>0&&garageIndex%driver.CharacterCatalog.Length==i;
                bool queued=driver.QueuedCharacterId==data.Id;
                bool best=owned&&driver.BestCharacterId==data.Id;
                arsenalArt[i].color=owned?CharacterColor(data):new Color(.10f,.16f,.20f,.9f);
                arsenalLocks[i].gameObject.SetActive(!owned);
                arsenalEdges[i].effectColor=equipped?Cyan:queued?Gold:new Color(0,0,0,0);
                arsenalSelection[i].effectColor=selected?Cream:new Color(0,0,0,0);
                string state=equipped?"EM USO":queued?"PRÓXIMA":null;
                SetBadge(arsenalState[i],state,equipped?Cyan:Gold,.03f,best?.42f:.97f);
                SetBadge(arsenalBest[i],best?"MAIS FORTE":null,Mint,state!=null?.43f:.03f,.97f);
            }
        }
    }
}
