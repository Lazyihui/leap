using System;
using UnityEngine;

namespace WJ {

    public static class PlayerDomain {

        public static PlayerEntity Spawn(GameContext ctx, Vector2 pos) {
            bool has = ctx.assetModule.Entity_TryGet(EntityType.Player, out var prefab);
            if (!has) {
                Debug.LogError("PlayerDomain.Spawn failed: Player prefab not found");
                return null;
            }

            var go = GameObject.Instantiate(prefab, pos, Quaternion.identity);
            var entity = go.GetComponent<PlayerEntity>();

            entity.Ctor();
            ctx.playerEntity = entity;
            return entity;
        }

    }
}