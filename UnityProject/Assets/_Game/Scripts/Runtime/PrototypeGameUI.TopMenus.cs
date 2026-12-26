using System;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DigAndWonder
{
    public sealed partial class PrototypeGameUI
    {
        private RectTransform topModal, topContent;
        private TextMeshProUGUI topTitle;
        private string topPage;
        private string localPlayerId;

        private void BuildTopMenus()
        {
            topModal = MakePanel("Top menu shade", combatRoot, new Color(.01f, .03f, .05f, .90f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            RectTransform card = MakeArtPanel("Top menu card", topModal, Color.white, "menu_background", .045f, .16f, .955f, .87f);
            MakeArtPanel("Menu title plaque",card,Color.white,"stage_plate",.06f,.905f,.81f,.985f);
            topTitle = MakeLabel("Top menu title", card, "", 38, Gold, new Vector2(.07f, .91f), new Vector2(.80f, .985f), TextAlignmentOptions.Center);
            MakeArtActionButton("Close top menu", card, "X", 32, .82f, .91f, .97f, .985f, CloseTopMenu, "slot");
            if(startFont!=null)topTitle.font=startFont;
            topTitle.outlineWidth=.10f;topTitle.outlineColor=Ink;
            topContent = Region("Top menu content", card, .075f, .055f, .925f, .87f);
            topModal.gameObject.SetActive(false);
            AudioListener.volume = Mathf.Clamp01(PlayerPrefs.GetFloat("dw.masterVolume", 1f));
            localPlayerId = PlayerPrefs.GetString("dw.localProfileId", "");
            if (string.IsNullOrEmpty(localPlayerId))
            {
                localPlayerId = Guid.NewGuid().ToString("N").Substring(0, 12).ToUpperInvariant();
                PlayerPrefs.SetString("dw.localProfileId", localPlayerId);
                PlayerPrefs.Save();
            }
        }

        private void OpenTopMenu(string page)
        {
            driver.SetMenuPaused(true);
            StopCaveMotion();
            DOTween.Kill(topModal);
            topModal.gameObject.SetActive(true);
            topModal.SetAsLastSibling();
            RectTransform card = (RectTransform)topContent.parent;
            bool fullPage=page.StartsWith("loja") || page=="equipamentos";
            card.anchorMin=new Vector2(fullPage?.015f:.045f,fullPage?.015f:.16f);
            card.anchorMax=new Vector2(fullPage?.985f:.955f,fullPage?.985f:.87f);
            ShowTopPage(page);
            topModal.localScale = new Vector3(.96f, .96f, 1f);
            topModal.DOScale(1f, .18f).SetEase(Ease.OutCubic);
        }

        private void CloseTopMenu()
        {
            DOTween.Kill(topModal);
            topModal.DOScale(.96f,.12f).OnComplete(()=>topModal.gameObject.SetActive(false));
            bool resume = currentTab == "MINA" || currentTab == "MELHORIAS";
            driver.SetMenuPaused(!resume);
            if (resume && driver.Simulation != null && driver.Simulation.IsActive && !driver.IsSaveBlocked) StartCaveMotion();
        }

        private void ClearTopContent()
        {
            for (int i = topContent.childCount - 1; i >= 0; i--)
            {
                GameObject child = topContent.GetChild(i).gameObject;
                child.SetActive(false);
                Destroy(child);
            }
        }

        private void TopButton(string label, float x0, float y0, float x1, float y1, UnityEngine.Events.UnityAction action, bool selected = false)
        {
            RectTransform button = MakeArtActionButton(label, topContent, label, 25, x0, y0, x1, y1, action, selected?"skin_tab_active":"skin_tab");
            button.GetComponent<Image>().color = Color.white;
        }

        private TextMeshProUGUI TopText(string text, float x0, float y0, float x1, float y1, int size = 25)
        {
            TextMeshProUGUI label = MakeLabel("Menu detail", topContent, text, size, Cream, new Vector2(x0, y0), new Vector2(x1, y1), TextAlignmentOptions.Left);
            if (readingFont != null) label.font = readingFont;
            return label;
        }

        private void ShowTopPage(string page)
        {
            topPage = page;
            DOTween.Kill(topContent);
            ClearTopContent();
            topContent.localScale = new Vector3(.98f,.98f,1);
            topContent.DOScale(1f,.16f).SetEase(Ease.OutCubic);
            if (page.StartsWith("perfil")) ShowProfilePage(page);
            else if (page.StartsWith("loja")) ShowStorePage(page);
            else if (page == "equipamentos") ShowEquipmentPage();
            else ShowSettingsPage();
            UiTypography.Normalize(topContent, hudFont, labelFont);
            UiPressFeedback.AttachAll(topContent);
        }

        private void ShowProfilePage(string page)
        {
            topTitle.text = "MEU PERFIL";
            TopButton("INFORMAÇÕES", .01f, .88f, .33f, .98f, () => ShowTopPage("perfil-info"), page == "perfil-info");
            TopButton("PREDEFINIÇÃO", .34f, .88f, .66f, .98f, () => ShowTopPage("perfil-equip"), page == "perfil-equip");
            TopButton("APARÊNCIA", .67f, .88f, .99f, .98f, () => ShowTopPage("perfil-visual"), page == "perfil-visual");
            string name = PlayerPrefs.GetString("dw.playerName", "Explorador");
            if (page == "perfil-info")
            {
                MakeIconSprite(topContent, SpriteFor("menu_avatar"), .055f, .635f, .265f, .825f, Color.white);
                MakeIcon(topContent,"skin_avatar",.005f,.59f,.315f,.87f,Color.white);
                TopText("NOME DO EXPLORADOR", .34f, .78f, .96f, .84f, 21);
                RectTransform inputPanel = MakeArtPanel("Name input", topContent, Color.white, "skin_field", .34f, .68f, .96f, .78f);
                inputPanel.GetComponent<Image>().raycastTarget = true;
                TMP_InputField input = inputPanel.gameObject.AddComponent<TMP_InputField>();
                TextMeshProUGUI inputText = MakeLabel("Name text", inputPanel, name, 28, Cream, new Vector2(.14f, .18f), new Vector2(.86f, .82f), TextAlignmentOptions.Left);
                input.textViewport = inputPanel; input.textComponent = inputText; input.characterLimit = 20; input.text = name;
                input.onEndEdit.AddListener(value => { string clean = value.Trim(); if (clean.Length == 0) clean = "Explorador"; PlayerPrefs.SetString("dw.playerName", clean); PlayerPrefs.Save(); input.text = clean; });
                MakeArtPanel("Account ID plate",topContent,Color.white,"skin_id",.025f,.51f,.975f,.64f);
                TopText("ID LOCAL  " + localPlayerId + "\nEste identificador pertence a este aparelho.", .23f, .53f, .90f, .62f, 22);
                TopButton("COPIAR ID", .58f, .43f, .96f, .51f, () => GUIUtility.systemCopyBuffer = localPlayerId);
                var profile = driver.Profile;
                CharacterLevelState level = driver.CurrentCharacterLevel;
                string xp = level.IsMaximum ? "Nível máximo" : level.ExperienceInLevel + " / " + level.ExperienceToNextLevel + " XP";
                string[] names={"EXPEDIÇÃO","BROCA","DESCOBERTAS","FROTA"};
                string[] values={GameplayHudModel.CampaignPosition(profile.CampaignStage),"Nv. "+level.Level+" • "+xp,profile.DiscoveryStages.Count+" / "+DiscoveryCatalog.Entries.Count,profile.Characters.Count+(profile.Characters.Count==1?" broca conquistada":" brocas conquistadas")};
                string[] icons={"nav_modes","attack","nav_album","nav_workshop"};
                for(int i=0;i<4;i++)
                {
                    float y=.335f-i*.097f;
                    RectTransform row=MakeArtPanel("Profile stat "+i,topContent,Color.white,"skin_stat",.04f,y,.96f,y+.09f);
                    MakeIcon(row,icons[i],.025f,.16f,.15f,.84f,Color.white);
                    TextMeshProUGUI statName=MakeLabel("Profile stat name",row,names[i],18,Gold,new Vector2(.23f,.50f),new Vector2(.94f,.82f),TextAlignmentOptions.Left);
                    statName.rectTransform.offsetMin=statName.rectTransform.offsetMax=new Vector2(0,-4);
                    MakeLabel("Profile stat value",row,values[i],24,Cream,new Vector2(.23f,.14f),new Vector2(.94f,.50f),TextAlignmentOptions.Left);
                }
            }
            else if (page == "perfil-equip")
            {
                var profile = driver.Profile;
                string drill = driver.EquippedCharacter == null ? "Broca" : driver.EquippedCharacter.DisplayName;
                string powers = "";
                foreach (AttackPowerRule rule in driver.Economy.Powers)
                {
                    int rank = EconomyProgression.PowerRank(profile, profile.EquippedCharacterId, rule.Id);
                    powers += "\n" + rule.Name + "  Nv. " + rank;
                }
                TopPlate(.07f, .15f, .93f, .86f);
                TopText("BROCA EQUIPADA\n" + drill + "  •  Nv. " + driver.CurrentCharacterLevel.Level + "\n\nMELHORIAS\nATQ  Nv. " + profile.AttackLevel + "    VIDA  Nv. " + profile.HealthLevel + "\nCADÊNCIA  Nv. " + profile.AttackSpeedLevel + "    REPARO  Nv. " + profile.RepairLevel + "\n\nPODERES DA BROCA" + powers + "\n\nDESCOBERTAS  " + profile.DiscoveryStages.Count + " / " + DiscoveryCatalog.Entries.Count, .12f, .17f, .88f, .84f, 25);
                TopButton("ABRIR OFICINA", .20f, .04f, .80f, .13f, () => { topModal.gameObject.SetActive(false); OpenProgression(); });
            }
            else
            {
                CharacterCombatData drill = driver.EquippedCharacter;
                MakeIconSprite(topContent, FindResourceSprite("Art/Drill/drill_pioneira", "idle_00"), .25f, .46f, .75f, .84f,
                    drill == null ? Color.white : new Color(drill.TintR, drill.TintG, drill.TintB));
                TopPlate(.08f, .22f, .92f, .42f);
                TopText((drill == null ? "" : drill.DisplayName.ToUpperInvariant() + "\n") + "Seu retrato acompanha a broca em uso.", .12f, .24f, .88f, .40f, 26).alignment = TextAlignmentOptions.Center;
            }
        }

        private void ShowStorePage(string page)
        {
            topTitle.text = "EMPÓRIO CRISTALINO";
            string[] tabs = { "OFERTAS", "CRISTAIS", "PACOTES", "BAÚS", "CAIXAS" };
            string[] pages = { "loja-suprimentos", "loja-cristais", "loja-pacotes", "loja-baus", "loja-loot" };
            for(int i=0;i<tabs.Length;i++){ string target=pages[i]; float x=i<3?.015f+i*.325f:.18f+(i-3)*.325f; float y=i<3?.92f:.83f; TopButton(tabs[i],x,y,x+.31f,y+.07f,()=>ShowTopPage(target),page==target); }
            WalletPill("crystal", driver.Profile.Crystals, .10f, .49f);
            WalletPill("gold_coin", driver.Profile.Gold, .51f, .90f);
            if(page=="loja-baus" || page=="loja-loot")
            {
                bool loot=page=="loja-loot";
                Image chest=MakeIcon(topContent,"product_chest",.20f,.47f,.80f,.74f,loot?new Color(.75f,.85f,1f):Color.white);
                chest.transform.DOScale(1.04f,1.1f).SetLoops(-1,LoopType.Yoyo).SetEase(Ease.InOutSine).SetUpdate(true).SetLink(chest.gameObject);
                if(loot)
                {
                    TopPlate(.08f,.375f,.92f,.465f);
                    TopText("CAIXA DE SUPRIMENTOS\nRecompensa aleatória",.12f,.38f,.88f,.46f,26).alignment=TextAlignmentOptions.Center;
                }
                else
                {
                    CountPill("nav_chests","SEUS BAÚS",driver.Profile.Chests,.07f,.495f);
                    CountPill("key","CHAVES",driver.Profile.Keys,.505f,.93f);
                }
                int cost=driver.Economy.GoldPackCrystalCost;
                string reason=null;
                if(loot){if(driver.Profile.Crystals<cost)reason="Cristais insuficientes.";}
                else if(driver.Profile.Chests<1)reason="Vença um guardião para ganhar um baú.";
                else if(driver.Profile.Keys<1)reason="Falta 1 chave. Compre em OFERTAS.";
                if(reason!=null)
                {
                    TopPlate(.08f,.295f,.92f,.365f);
                    TopText(reason,.12f,.30f,.88f,.36f,26).alignment=TextAlignmentOptions.Center;
                }
                RectTransform open=MakeArtActionButton("Open chest",topContent,loot?"ABRIR  "+cost:"ABRIR BAÚ",30,.16f,.17f,.84f,.285f,()=>OpenStoreChest(loot),"hud_panel");
                InsetButtonLabel(open,loot?.22f:.10f,.90f);
                if(loot)MakeIcon(open,"crystal",.12f,.22f,.24f,.78f,Color.white);
                if(reason!=null)
                {
                    open.GetComponent<Button>().interactable=false;
                    open.GetComponent<Image>().color=new Color(.40f,.45f,.50f);
                }
                TopButton("VER CHANCES",.20f,.04f,.80f,.14f,ShowChestOdds);
                return;
            }
            if(page=="loja-suprimentos")
            {
                StoreCard("CHAVE DE BAÚ","Uma chave para seus baús", "nav_chests",driver.Economy.KeyCrystalCost+" cristais",.05f,.41f,.49f,.74f,()=>{bool ok=driver.TryPurchaseKey(); StoreMessage(ok?"Chave recebida!":"Cristais insuficientes ou compra indisponível.");});
                StoreCard("RESERVA DE OURO","Melhore sua expedição", "gold_coin",driver.Economy.GoldPackCrystalCost+" cristais",.51f,.41f,.95f,.74f,()=>{bool ok=driver.TryPurchaseGoldPack();StoreMessage(ok?"Ouro recebido!":"Cristais insuficientes ou compra indisponível.");});
                TopPlate(.08f,.16f,.92f,.32f);
                TopText("Cristais são conquistados nas fases. As trocas usam o saldo da sua expedição.",.12f,.17f,.88f,.31f,25).alignment=TextAlignmentOptions.Center;
                return;
            }
            string[] labels=page=="loja-cristais"?new[]{"BOLSA DE CRISTAIS","CAIXA DE CRISTAIS","COFRE DE CRISTAIS","RESERVA CRISTALINA"}:new[]{"KIT EXPLORADOR","KIT OFICINA","KIT DESCOBERTA","KIT EXPEDIÇÃO"};
            for(int i=0;i<4;i++){float x=.05f+(i%2)*.46f;float y=i<2?.41f:.05f;StoreCard(labels[i],null,page=="loja-cristais"?"core":"nav_chests","EM BREVE",x,y,x+.44f,y+.33f,null);}
        }

        private void WalletPill(string icon, int value, float x0, float x1)
        {
            RectTransform pill = MakeArtPanel("Wallet pill", topContent, new Color(.03f, .08f, .11f, .90f), "hud_panel", x0, .748f, x1, .815f);
            MakeIcon(pill, icon, .07f, .16f, .28f, .84f, Color.white);
            MakeLabel("Wallet value", pill, GameplayHudModel.Number(value), 28, Cream, new Vector2(.32f, .10f), new Vector2(.90f, .90f), TextAlignmentOptions.Center);
        }

        private void CountPill(string icon, string name, int value, float x0, float x1)
        {
            RectTransform pill = MakeArtPanel("Count pill", topContent, new Color(.03f, .08f, .11f, .90f), "hud_panel", x0, .375f, x1, .465f);
            MakeIcon(pill, icon, .06f, .14f, .30f, .86f, Color.white);
            MakeLabel("Count name", pill, name, 22, Gold, new Vector2(.32f, .20f), new Vector2(.72f, .80f), TextAlignmentOptions.Left);
            MakeLabel("Count value", pill, GameplayHudModel.Number(value), 32, Cream, new Vector2(.72f, .14f), new Vector2(.93f, .86f), TextAlignmentOptions.Center);
        }

        private void ShowSettingsPage()
        {
            topTitle.text = "CONFIGURAÇÕES";
            int volume = Mathf.RoundToInt(AudioListener.volume * 100f);
            // Blocos de leitura em chapa escura; botões de volume largos o bastante para o toque (alvo de 48 pt ou mais).
            MakeArtPanel("Volume plate", topContent, new Color(.03f, .08f, .11f, .86f), "hud_panel", .06f, .59f, .94f, .88f);
            MakeArtPanel("Info plate", topContent, new Color(.03f, .08f, .11f, .86f), "hud_panel", .06f, .07f, .94f, .32f);
            TopText("VOLUME GERAL\n" + volume + "%", .10f, .745f, .50f, .865f, 28);
            TopButton("−", .49f, .745f, .69f, .865f, () => ChangeVolume(-.1f));
            TopButton("+", .71f, .745f, .91f, .865f, () => ChangeVolume(.1f));
            TopText("MÚSICA\n" + Mathf.RoundToInt(GameAudio.MusicVolume * 100f) + "%", .10f, .605f, .50f, .725f, 28);
            TopButton("−", .49f, .605f, .69f, .725f, () => ChangeMusicVolume(-.1f));
            TopButton("+", .71f, .605f, .91f, .725f, () => ChangeMusicVolume(.1f));
            TopButton("MEU PERFIL",.09f,.47f,.91f,.58f,()=>OpenTopMenu("perfil-info"));
            TopButton("COMO JOGAR", .09f, .34f, .49f, .45f, () => { topModal.gameObject.SetActive(false); OpenHelp(); });
            TopButton("ÁLBUM", .51f, .34f, .91f, .45f, OpenAlbumFromSettings);
            TopText("IDIOMA  Português (Brasil)\n\nVERSÃO  " + Application.version + "\n\nID LOCAL  " + localPlayerId, .10f, .09f, .90f, .30f, 24);
        }

        private void ChangeMusicVolume(float amount)
        {
            GameAudio.MusicVolume += amount;
            ShowTopPage("configuracoes");
        }

        private void ChangeVolume(float amount)
        {
            AudioListener.volume = Mathf.Clamp01(AudioListener.volume + amount);
            PlayerPrefs.SetFloat("dw.masterVolume", AudioListener.volume);
            PlayerPrefs.Save();
            ShowTopPage("configuracoes");
        }
    }
}
