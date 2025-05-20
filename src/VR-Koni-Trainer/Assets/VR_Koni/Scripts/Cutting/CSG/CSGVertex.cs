using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CSGV1
{
    public class CSGVertex
    {
        public CSGVector pos { get; set; }
        public CSGVector normal { get; set; }
        public CSGVector uv { get; set; }

        public CSGVertex(CSGVector pos,CSGVector normal, CSGVector uv)
        {
            this.pos = pos;
            this.normal = normal;
            this.uv = uv;
            this.uv.z = 0;

        }

        public CSGVertex(float[] pos, float[] normal)
        {
            this.pos = new CSGVector(pos);
            this.normal = new CSGVector(normal);
            this.uv = new CSGVector(0,0,0);
        }

        public CSGVertex(float[] pos,float[] normal, float[] uv)
        {
            this.pos = new CSGVector(pos);
            this.normal = new CSGVector(normal);
            this.uv = new CSGVector(uv);
            this.uv.z = 0;
        }

        public CSGVertex(CSGVector pos,CSGVector normal)
        {
            this.pos = pos;
            this.normal = normal;
            this.uv = new CSGVector(0,0,0);

        }

        public CSGVertex clone()
        {
            return new CSGVertex(this.pos.clone(), this.normal.clone(), this.uv.clone());
        }

        public void flip()
        {
            this.normal = this.normal.negated();
        }

        public CSGVertex interpolate(CSGVertex other,float t)
        {
            return new CSGVertex(this.pos.lerp(other.pos, t), this.normal.lerp(other.normal, t), this.uv.lerp(other.uv, t));
        }

    }
}
