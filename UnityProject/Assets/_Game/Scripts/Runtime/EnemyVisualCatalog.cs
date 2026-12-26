namespace DigAndWonder
{
    /// <summary>
    /// Elenco visual por capítulo. Só escolhe o desenho: arquétipo, regras e save continuam na simulação.
    /// Ágil = voador; blindado = casco/pedra; carga = quem investe.
    /// </summary>
    public static class EnemyVisualCatalog
    {
        // Comum, ágil, blindado, carga, mini-chefe, guardião.
        private static readonly string[][] Chapters =
        {
            new[] { "slime_terra", "morcego_cascalho_ii", "besouro_pedra", "toupeira_pavio", "mineiro_sonolento", "tatu_fossil" },
            new[] { "cogumelo_po", "morcego_cascalho_ii", "besouro_pedra", "toupeira_pavio", "goblin_picareta", "golem_cascalho" },
            new[] { "slime_terra", "abelha_ambar", "caramujo_miudo", "goblin_picareta", "mineiro_sonolento", "xilo_rocha" },
            new[] { "cogumelo_po", "abelha_ambar", "besouro_pedra", "toupeira_pavio", "aranha_ferro", "lagarto_basaltico" },
            new[] { "aranha_argila", "morcego_cascalho_ii", "caramujo_miudo", "goblin_picareta", "mineiro_sonolento", "aranha_ferro" },
            new[] { "slime_terra", "abelha_ambar", "xilo_rocha", "toupeira_pavio", "goblin_picareta", "eco_azul" },
            new[] { "cogumelo_po", "morcego_cascalho_ii", "caramujo_miudo", "lagarto_basaltico", "mineiro_sonolento", "aranha_argila" },
            new[] { "aranha_ferro", "eco_azul", "besouro_pedra", "goblin_picareta", "lagarto_basaltico", "golem_cascalho" },
            new[] { "slime_terra", "abelha_ambar", "xilo_rocha", "lagarto_basaltico", "mineiro_sonolento", "eco_azul" },
            new[] { "aranha_ferro", "eco_azul", "golem_cascalho", "lagarto_basaltico", "goblin_picareta", "tatu_fossil" }
        };

        public static int Chapter(int stage) => System.Math.Max(0, System.Math.Min(Chapters.Length - 1, (stage - 1) / 10));

        public static string[] ChapterIds(int stage) => Chapters[Chapter(stage)];

        public static string Resolve(int stage, bool isBoss, EnemyArchetype archetype, string fallback)
        {
            string[] cast = ChapterIds(stage);
            if (isBoss) return stage % 10 == 5 ? cast[4] : stage % 10 == 0 ? cast[5] : fallback;
            switch (archetype)
            {
                case EnemyArchetype.Swift: return cast[1];
                case EnemyArchetype.Armored: return cast[2];
                case EnemyArchetype.Charger: return cast[3];
                default: return cast[0];
            }
        }
    }
}
