using UnityEngine;
namespace ShadowHitchhiker
{
    internal sealed class Outline
    {
        private readonly PolygonCollider2D body;
        private readonly Vector2[][] points;
        private bool mirror;
        internal Outline(SpriteRenderer sprite,params int[][] paths)
        {
            var b=sprite.sprite.bounds;
            body=sprite.gameObject.AddComponent<PolygonCollider2D>();
            body.pathCount=paths.Length;
            var first=sprite.GetComponent<CircleCollider2D>();
            if(first)body.sharedMaterial=first.sharedMaterial;
            points=new Vector2[paths.Length][];
            float pixels=sprite.sprite.pixelsPerUnit;
            for(int k=0;k<paths.Length;k++){
                int[] vertices=paths[k];
                var p=points[k]=new Vector2[vertices.Length/2];
                for(int j=0;j<p.Length;j++)
                    p[j]=new Vector2(b.min.x+vertices[2*j]/pixels,b.max.y-vertices[2*j+1]/pixels);
                body.SetPath(k,p);
            }
        }
        internal void Face(bool flip){
            if(flip==mirror||!body)return;
            mirror=flip;
            for(int k=0;k<points.Length;k++){
                var p=points[k];
                for(int j=0;j<p.Length;j++)p[j].x=-p[j].x;
                body.SetPath(k,p);
            }
        }
    }
}
