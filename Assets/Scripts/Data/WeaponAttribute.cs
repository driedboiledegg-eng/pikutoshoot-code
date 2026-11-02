// 武器の属性
public enum WeaponElement
{
    Physical, // 物理
    Magic,    // 魔法
    Blood     // 血
}

// 武器の種類
public enum WeaponType
{
    Attack, // 攻
    Defense // 防
}

// 2つの弾が当たった時の結果
public enum CollisionResult
{
    Cancel,    // 相殺（HPを削り合う）
    Penetrate, // 貫通（無視）
}

// 属性×種類の相互作用を計算するクラス
public static class WeaponAttributeSystem
{
    // 2つの弾が衝突した時の結果を返す
    // attacker = 攻撃してきた弾の属性
    // defender = 受け止める弾の属性
    public static CollisionResult GetResult(
        WeaponElement attackerElement,
        WeaponElement defenderElement,
        WeaponType defenderType)
    {
        // 防タイプでなければ相互作用なし
        if (defenderType != WeaponType.Defense)
            return CollisionResult.Penetrate;

        // ★ 2026-11-02 4章 大実験：物理と魔法が入れ替わっている間は、攻める側の属性を入れ替えて見る
        attackerElement = Chapter4Field.Swap(attackerElement);

        // 血・防は全属性を相殺できる
        if (defenderElement == WeaponElement.Blood)
            return CollisionResult.Cancel;

        // 血・攻は血・防以外を貫通する
        if (attackerElement == WeaponElement.Blood)
            return CollisionResult.Penetrate;

        // 物理・攻 vs 魔法・防 → 貫通
        if (attackerElement == WeaponElement.Physical &&
            defenderElement == WeaponElement.Magic)
            return CollisionResult.Penetrate;

        // 魔法・攻 vs 物理・防 → 貫通
        if (attackerElement == WeaponElement.Magic &&
            defenderElement == WeaponElement.Physical)
            return CollisionResult.Penetrate;

        // それ以外（同属性）→ 相殺
        return CollisionResult.Cancel;
    }
}