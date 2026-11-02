using System.Collections.Generic;
using UnityEngine;

// ★ 6章（商人の大陸）の武器の仕組み（2026-11-02）。値は WeaponData の「6章」の項目
//   ・金貨袋：当てるたびにゴールドが手に入る（敵が当てるとプレイヤーのゴールドが減る）
//   ・捕縛の鎖・断罪の鎖枷：当てた敵と近くの敵をつなぎ、片方へのダメージの一部がもう片方にも入る（敵が使うとプレイヤーの武器が遅くなる）
//   ・隠し短剣・影の短剣：守りの武器に狙われない（WeaponData.ignoreGuard を WeaponBase・EnemyWeapon が読む）
public static class Chapter6Hits
{
    static readonly Color Gold = new Color(1f, 0.85f, 0.3f, 1f);
    static readonly Color Chain = new Color(0.85f, 0.85f, 0.9f, 0.9f);

    class Link { public List<EnemyController> members = new List<EnemyController>(); public float until, ratio; }
    static readonly List<Link> links = new List<Link>();
    static bool sharing;

    public static void OnHitEnemy(WeaponData d, EnemyController enemy)
    {
        if (d == null || enemy == null) return;
        if (d.goldOnHit > 0 && GameManager.Instance != null)
        {
            GameManager.Instance.AddGold(d.goldOnHit);
            SkillParticles.Burst(enemy.transform.position + Vector3.up * 0.4f, Gold, 4, 2f, 0.4f, 0.08f, -2f);
        }
        if (d.linkCount >= 2) LinkAround(enemy, d.linkCount, d.linkRatio, d.linkSeconds);
    }

    public static void OnHitPlayer(WeaponData d, PlayerController pc)
    {
        if (d == null || pc == null) return;
        if (d.goldOnHit > 0 && GameManager.Instance != null)
        {
            GameManager.Instance.gold = Mathf.Max(0, GameManager.Instance.gold - d.goldOnHit * 3);
            SkillParticles.Burst(pc.transform.position + Vector3.up * 0.4f, Gold, 5, 2.5f, 0.5f, 0.08f, 1f);
        }
        if (d.linkCount >= 2) SkillStatus.Of(pc).Add(3f, speed: 0.6f);   // 武器が鎖でつながれて重い
    }

    // 当てた敵と、近くの敵をつなぐ
    static void LinkAround(EnemyController first, int count, float ratio, float seconds)
    {
        links.RemoveAll(l => l.members.Count == 0 || Time.time >= l.until);
        foreach (Link l in links) if (l.members.Contains(first)) return;   // もうつながっている
        List<EnemyController> near = new List<EnemyController>();
        foreach (EnemyController e in EnemyController.Active)
        {
            if (e == null || e == first || e.IsDeadNow || e.IsCharmed || e.isObjective) continue;
            if (Vector2.Distance(e.transform.position, first.transform.position) > 2.6f) continue;
            near.Add(e);
        }
        if (near.Count == 0) return;
        near.Sort((a, b) => Vector2.Distance(a.transform.position, first.transform.position).CompareTo(Vector2.Distance(b.transform.position, first.transform.position)));
        Link link = new Link { until = Time.time + seconds, ratio = ratio };
        link.members.Add(first);
        for (int i = 0; i < near.Count && link.members.Count < count; i++) link.members.Add(near[i]);
        links.Add(link);
        for (int i = 1; i < link.members.Count; i++)
            Chapter4Runner.Line(link.members[0].transform.position, link.members[i].transform.position, Chain, 0.06f, 0.6f);
        Chapter4Runner.Run(Draw(link));
    }

    static System.Collections.IEnumerator Draw(Link link)
    {
        while (Time.time < link.until)
        {
            yield return new WaitForSeconds(0.25f);
            link.members.RemoveAll(e => e == null || e.IsDeadNow);
            if (link.members.Count < 2) yield break;
            for (int i = 1; i < link.members.Count; i++)
                Chapter4Runner.Line(link.members[0].transform.position, link.members[i].transform.position, new Color(0.85f, 0.85f, 0.9f, 0.45f), 0.04f, 0.3f);
        }
    }

    // EnemyController.TakeDamage から：つながった敵にも入る
    public static void ShareLinked(EnemyController hit, float damage, WeaponElement? element)
    {
        if (sharing || links.Count == 0) return;
        Link link = null;
        foreach (Link l in links) if (Time.time < l.until && l.members.Contains(hit)) { link = l; break; }
        if (link == null) return;
        sharing = true;
        foreach (EnemyController e in new List<EnemyController>(link.members))
        {
            if (e == null || e == hit || e.IsDeadNow) continue;
            e.TakeDamage(damage * link.ratio, 1f, false, element);
            SkillParticles.Burst(e.transform.position + Vector3.up * 0.3f, Chain, 3, 1.5f, 0.25f, 0.06f);
        }
        sharing = false;
    }
}
