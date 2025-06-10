Shader "Custom/RayMarcher_WorldSpace" {
    Properties {
        _ObjectOnePos("Object One Position", Vector) = (0, 0, 0, 0)
        _ObjectOneRot("Object One Rotation", Vector) = (0, 0, 0, 0)
        _ObjectTwoPos("Object Two Position", Vector) = (0, 0, 0, 0)
        _ObjectTwoRot("Object Two Rotation", Vector) = (0, 0, 0, 0)

        _Albedo_1("Color of the Object", Color) = (.45, .37, .67, 1)
        _Albedo_2("Color of the Object", Color) = (0, 0, 0, 1)
        _SpecularColor("Specular color", Color) = (1, 1, 1, 1)
        _Shininess("Shininess of the Object", float) = 16

        _Metallic     ("Metallic", Range(0,1))  = 0.0
        _Roughness    ("Roughness", Range(0.05,1)) = 0.2

        _MainTex ("Albedo (RGB)", 2D) = "white" {}
        _BumpMap("Normal Map", 2D) = "bump" {}
        _CancerTex("Cancer Texture", 2D) = "cancer" {}
        _MetallicGlossMap("Metallic (R) + Smoothness (A)", 2D) = "white" {}
        _CutTex ("Cut Albedo (RGB)", 2D) = "white" {}
        _TriplanarBlend     ("Blend Sharpness",  Float) = 1
        
        // New properties for SDF volume
        _SDFTexture ("SDF Volume Texture", 3D) = "white" {}
        _SDFVolumeMin ("SDF Volume Min", Vector) = (-1, -1, -1, 0)
        _SDFVolumeMax ("SDF Volume Max", Vector) = (1, 1, 1, 0)
    }

    SubShader {
        Tags { "RenderType"="Opaque" "Queue"="Geometry"}
        Cull Off
        ZWrite On

        Pass {
            Tags { "LightMode" = "ForwardBase" }
            
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 4.5
            #pragma hardware_tier_variants
            #include "UnityCG.cginc"
            #include "UnityLightingCommon.cginc"

            // enum
            #define SHAPE_TYPE_AMOUNT 3
            #define SHAPE_TYPE_SPHERE 0
            #define SHAPE_TYPE_BOX 1
            #define SHAPE_TYPE_SLING 2

            // (Optional but recommended) make sure you compile the forward variants:
            #pragma multi_compile_fwdbase
            #pragma multi_compile_fwdadd

            // float4 _Color;
            
            float3 _ObjectOnePos;
            float4 _ObjectOneRotQuat;
            float3 _ObjectTwoPos;
            float4 _ObjectTwoRotQuat;

            float4 _Albedo_1;
            float4 _Albedo_2;
            float4 _SpecularColor;
            float  _Shininess;
            float  _Metallic;
            float  _Roughness;

            sampler2D _MainTex;
            sampler2D _CancerTex;
#if defined(UNITY_HARDWARE_TIER3)
            sampler2D _BumpMap;
            sampler2D _MetallicGlossMap;
#endif
            sampler2D _CutTex;
            float4    _MainTex_ST;
#if defined(UNITY_HARDWARE_TIER3)
            float4    _BumpMap_ST;
            float4    _MetallicGlossMap_ST;
#endif
            float4    _CutTex_ST;
            float     _TriplanarBlend;

            // SDF volume texture and bounds
            sampler3D _SDFTexture;
            float3 _SDFVolumeMin;
            float3 _SDFVolumeMax;
            float _CutRadius;

            struct SphereParams {
                float radius;
            };

            struct BoxParams {
                float3 halfDimensions;
            };

            struct SlingParams
            {
                float radius;
                float xScale;
                float boxHeight;
                float extrusionHeight;
            };

#if defined(SHADER_API_D3D11) || defined(SHADER_API_D3D12)

            // DEBUG
            StructuredBuffer<uint> _DebugShapeTypeIDsAmount;
            StructuredBuffer<float3> _DebugPositions;   // one float3 per position
            StructuredBuffer<float4> _DebugRotations;   // one float4 per rotation
            StructuredBuffer<float> _DebugMatIDs;
            StructuredBuffer<SphereParams> _DebugSphereParams;
            StructuredBuffer<BoxParams> _DebugBoxParams;
            StructuredBuffer<SlingParams> _DebugSlingParams;
            bool _DebugEnabled = false;

#endif

            static const float MatDebug = 0.;
            static const float Mat0 = 1.0;
            static const float Mat2 = 2.0;
            static const float Mat3 = 3.0;
            static const float Mat4 = 4.0;
            static const float Mat5 = 5.0;

            struct appdata {
                float4 vertex : POSITION;
            };

            struct v2f {
                float4 pos : SV_POSITION;
                float3 worldPos : TEXCOORD0;
                float3 localPos : TEXCOORD1;
                float4 projPos : TEXCOORD2;
                float4x4 objectToWorld : TEXCOORD3;
                float4x4 worldToObject : TEXCOORD11;
            };

            v2f vert(appdata v) {
                v2f o;
                float4 worldPos = mul(unity_ObjectToWorld, v.vertex);
                o.worldPos = worldPos.xyz;
                o.localPos = v.vertex.xyz; // Store local position for ray calculation
                o.pos = UnityObjectToClipPos(v.vertex);
                o.projPos = ComputeScreenPos(o.pos);
                COMPUTE_EYEDEPTH(o.projPos.z); // Calculate eye depth
                
                // Pass transformation matrices to the fragment shader
                o.objectToWorld = unity_ObjectToWorld;
                o.worldToObject = unity_WorldToObject;
                
                return o;
            }
            
            float2x2 rot2D(float angle) {
                float s = sin(angle);
                float c = cos(angle);
                return float2x2(c, -s, s, c);
            }

            float sdSphere(float3 p, SphereParams params) {
                return length(p) - params.radius;
            }

            float sdBox(float3 p, BoxParams params) {
                float3 d = abs(p) - params.halfDimensions;
                return min(max(d.x, max(d.y, d.z)), 0.0) + length(max(d, 0.0));
            }

            // Accurate ellipse SDF (converted from GLSL to HLSL)
            float sdEllipse(float2 p, float2 ab)
            {
                p = abs(p); 
                if(p.x > p.y) {
                    float2 temp = p;
                    p.x = temp.y; 
                    p.y = temp.x;
                    
                    temp = ab;
                    ab.x = temp.y; 
                    ab.y = temp.x;
                }
                
                float l = ab.y*ab.y - ab.x*ab.x;
                float m = ab.x*p.x/l;      float m2 = m*m; 
                float n = ab.y*p.y/l;      float n2 = n*n; 
                float c = (m2+n2-1.0)/3.0; float c3 = c*c*c;
                float q = c3 + m2*n2*2.0;
                float d = c3 + m2*n2;
                float g = m + m*n2;
                float co;
                
                if(d < 0.0)
                {
                    float h = acos(q/c3)/3.0;
                    float s = cos(h);
                    float t = sin(h)*sqrt(3.0);
                    float rx = sqrt(-c*(s + t + 2.0) + m2);
                    float ry = sqrt(-c*(s - t + 2.0) + m2);
                    co = (ry+sign(l)*rx+abs(g)/(rx*ry)- m)/2.0;
                }
                else
                {
                    float h = 2.0*m*n*sqrt(d);
                    float s = sign(q+h)*pow(abs(q+h), 1.0/3.0);
                    float u = sign(q-h)*pow(abs(q-h), 1.0/3.0);
                    float rx = -s - u - c*4.0 + 2.0*m2;
                    float ry = (s - u)*sqrt(3.0);
                    float rm = sqrt(rx*rx + ry*ry);
                    co = (ry/sqrt(rm-rx)+2.0*g/rm-m)/2.0;
                }
                
                float2 r = ab * float2(co, sqrt(1.0-co*co));
                return length(r-p) * sign(p.y-r.y);
            }

            float sdSling(float3 p, SlingParams params)
            {
                // PART 1: ELLIPSE (proper ellipse SDF, not squished circle)
                float absXScale = abs(params.xScale);
                
                // Set ellipse dimensions: [x-radius, y-radius]
                // x-radius gets scaled by xScale parameter
                float2 ellipseRadii = float2(params.radius * absXScale, params.radius);
                
                // Use the precise ellipse SDF
                float ellipseSdf = sdEllipse(p.xy, ellipseRadii);
                
                // Cut off the bottom half of the ellipse (only keep +y portion)
                float halfEllipseSdf = max(ellipseSdf, -p.y);
                
                // Extrude along z-axis
                float2 w1 = float2(halfEllipseSdf, abs(p.z) - params.extrusionHeight);
                float extrudedHalfEllipse = min(max(w1.x, w1.y), 0.0) + length(max(w1, 0.0));
                
                // PART 2: BOX UNDERNEATH
                // Width of the ellipse at y=0 is exactly 2*a where a is the x-radius
                float boxWidth = 2.0 * params.radius * absXScale;
                float2 boxSize = float2(boxWidth * 0.5, params.boxHeight + 0.0004);
                
                // Position box so its top edge is exactly at y=0
                float3 boxPos = float3(p.x, p.y + boxSize.y - 0.0004, p.z);
                
                // Calculate box SDF
                float2 d = abs(boxPos.xy) - boxSize;
                float boxSdf2D = length(max(d, 0.0)) + min(max(d.x, d.y), 0.0);
                
                // Extrude the box with the same height as the half-ellipse
                float2 w2 = float2(boxSdf2D, abs(p.z) - params.extrusionHeight);
                float extrudedBox = min(max(w2.x, w2.y), 0.0) + length(max(w2, 0.0));
                
                // Combine the two shapes (union)
                return min(extrudedHalfEllipse, extrudedBox);
            }

            float smoothMin(float a, float b, float k) 
            {
                float h = max(k - abs(a - b), 0.0) / k;
                return min(a, b) - h * h * k * 0.25;
            }

            float smoothMax(float a, float b, float k) 
            {
                // Same logic as smooth min, but with negated inputs and output
                float h = max(k - abs(a - b), 0.0) / k;
                return max(a, b) + h * h * k * 0.25;
            }

            float sdKoni(float3 p, float radius, float ySquish, float holeRadius, float blend)
            {
                // Apply y-squish to the input position
                float3 squishP = p;
                squishP.y /= ySquish;
                
                // Basic hemisphere calculation with squished coordinates
                float basicDist = length(squishP) - radius;
                
                // Cut off bottom for hemisphere (accounting for squish)
                float hemisphereDist = max(basicDist, -squishP.y);

                float cylinderDist = length(squishP.xz) - holeRadius;

                hemisphereDist = smoothMax(hemisphereDist, -cylinderDist, blend);
                
                // Scale the distance to account for the y-squish transformation
                // This correction is crucial for maintaining an exact SDF
                float scaleFactor = min(1.0, ySquish);
                hemisphereDist *= scaleFactor;
                
                return hemisphereDist;
            }

            // Sample the SDF volume texture and convert to world space
            float sampleSDFVolume(float3 p) {
                // Convert from world space to texture space (0-1)
                float3 uv = (p - _SDFVolumeMin) / (_SDFVolumeMax - _SDFVolumeMin);
                
                // Check if point is outside the volume
                if (any(uv < 0.0) || any(uv > 1.0)) {
                    return 1e10; // Far away distance
                }
                
                // Sample with trilinear interpolation (automatically done by the GPU)
                return tex3D(_SDFTexture, uv).r;
            }

            float sampleSDFVolume2(float3 p) {
                // Convert from world space to texture space (0-1)
                float3 uv = (p - _SDFVolumeMin) / (_SDFVolumeMax - _SDFVolumeMin);
                
                // Check if point is outside the volume
                if (any(uv < 0.0) || any(uv > 1.0)) {
                    //return 0; // Far away distance
                }
                
                // Sample with trilinear interpolation (automatically done by the GPU)
                return tex3D(_SDFTexture, uv).r;
            }
            
            inline float opUnion(float d1, float d2) {
                return min(d1, d2);
            }

            inline float opSmoothUnion(float d1, float d2, float k) {
                float h = clamp(0.5 + 0.5*(d2-d1)/k, 0.0, 1.0);
                return lerp(d2, d1, h) - k*h*(1.0-h);
            }

            inline float2 opU(float2 d1, float2 d2) {
                return (d1.x < d2.x) ? d1 : d2;
            }

            inline float2 opD(float2 d1, float2 d2) {
                return (-d1.x > d2.x) ? float2(-d1.x, d1.y) : d2;
            }

            inline float2 opI(float2 d1, float2 d2) {
                return (d1.x > d2.x) ? d1 : d2;
            }

            float3 rotateWithQuaternion(float3 p, float4 q)
            {
                float3 v = float3(q.x, q.y, q.z);
                float s = q.w;
                return p + 2.0 * cross(cross(p, v) + s * p, v);
            }

            float4 GetInverseRotation(float4 q)
            {
                return float4(-q.x, -q.y, -q.z, q.w);
            }

            float4 QuaternionMultiply(float4 q1, float4 q2) {
                return float4(
                    q1.w * q2.x + q1.x * q2.w + q1.y * q2.z - q1.z * q2.y,
                    q1.w * q2.y - q1.x * q2.z + q1.y * q2.w + q1.z * q2.x,
                    q1.w * q2.z + q1.x * q2.y - q1.y * q2.x + q1.z * q2.w,
                    q1.w * q2.w - q1.x * q2.x - q1.y * q2.y - q1.z * q2.z
                );
            }

            float2 map(float3 p) {
                // Using world space positions directly
                float3 k_origin = p - _ObjectOnePos;
                k_origin = rotateWithQuaternion(k_origin, _ObjectOneRotQuat);
                
                float3 s_origin = p - _ObjectTwoPos;
                s_origin = rotateWithQuaternion(s_origin, _ObjectTwoRotQuat);
                
                float2 d = float2(sdKoni(k_origin, 0.0285, 0.75, 0.00275, 0.0075), Mat2);
                float2 d2 = float2(sdKoni(s_origin, 0.0285, 0.75, 0.00275, 0.0075), Mat3);
                
                // Sample the pre-calculated SDF texture
                float sdfValue1 = sampleSDFVolume(p);
                d = opD(float2(sdfValue1, Mat4), d);
                //float sdValue2 = sampleSDFVolume(p + float3(-0.03,-0.06, 0.0));
                //float sdValue2 = sampleSDFVolume(rotateWithQuaternion(p + (_ObjectOnePos - _ObjectTwoPos), QuaternionMultiply(GetInverseRotation(_ObjectOneRotQuat), _ObjectTwoRotQuat)));
                // First transform to ObjectTwo's local space with proper quaternion orientation
                float3 localPoint = rotateWithQuaternion(p - _ObjectTwoPos, _ObjectTwoRotQuat);

                // Then transform to ObjectOne's space with the inverse of expected rotation
                float3 transformedPoint = rotateWithQuaternion(localPoint, GetInverseRotation(_ObjectOneRotQuat)) + _ObjectOnePos;
                float sdValue2 = sampleSDFVolume2(transformedPoint);
                
                d2 = opI(float2(sdValue2, Mat5), d2);
                d = opU(d, d2);
                
#if defined(SHADER_API_D3D11) || defined(SHADER_API_D3D12)

                // Debug SDF sampling
                if (_DebugEnabled > 0.5)
                {
                    uint counter = 0;

                    for (uint i = 0; i < _DebugShapeTypeIDsAmount[SHAPE_TYPE_SPHERE]; i++)
                    {
                        float3 pos = _DebugPositions[counter]; // Already in world space
                        pos = p - pos;
                        pos = rotateWithQuaternion(pos, _DebugRotations[counter]);
                        float dist = sdSphere(pos, _DebugSphereParams[i]);
                        float matID = _DebugMatIDs[counter];
                        d = opU(float2(dist, matID), d);
                        counter++;
                    }

                    for (uint i = 0; i < _DebugShapeTypeIDsAmount[SHAPE_TYPE_BOX]; i++)
                    {
                        float3 pos = _DebugPositions[counter]; // Already in world space
                        pos = p - pos;
                        pos = rotateWithQuaternion(pos, _DebugRotations[counter]);
                        float dist = sdBox(pos, _DebugBoxParams[i]);
                        float matID = _DebugMatIDs[counter];
                        d = opU(float2(dist, matID), d);
                        counter++;
                    }

                    for (uint i = 0; i < _DebugShapeTypeIDsAmount[SHAPE_TYPE_SLING]; i++)
                    {
                        float3 pos = _DebugPositions[counter]; // Already in world space
                        pos = p - pos;
                        pos = rotateWithQuaternion(pos, _DebugRotations[counter]);
                        float dist = sdSling(pos, _DebugSlingParams[i]);
                        float matID = _DebugMatIDs[counter];
                        d = opU(float2(dist, matID), d);
                        counter++;
                    }
                }

#endif

                return d;
            }

            float3 calcNormal(float3 p) {
                const float h = 0.0001;
                const float2 k = float2(1., -1.);
                return normalize(
                    k.xyy * map(p + k.xyy*h).x + 
                    k.yyx * map(p + k.yyx*h).x + 
                    k.yxy * map(p + k.yxy*h).x + 
                    k.xxx * map(p + k.xxx*h).x
                );
            }

            struct RayMarchResult {
                float4 color;
                float depth;
                bool hit;
                float3 worldPos; // Store world position of hit for depth calculation
            };

            float3 UnpackNormalMap(float4 c) {
                c.y = 1.0 - c.y;
                return normalize(2.0 * c.xyz - 1.0);
            }

            float3 TriplanarMapNormal(sampler2D tex, float4 texST, float3 p, float3 op, float4 or, float3 n) {
                float3 stickyPoint = rotateWithQuaternion(p - op, or);
                float mipmap = 0.0;
                float3 xProj = UnpackNormalMap(tex2Dlod(tex, float4(stickyPoint.yz * texST.xy + texST.zw, 0, mipmap)));
                float3 yProj = UnpackNormalMap(tex2Dlod(tex, float4(stickyPoint.xz * texST.xy + texST.zw, 0, mipmap)));
                float3 zProj = UnpackNormalMap(tex2Dlod(tex, float4(stickyPoint.xy * texST.xy + texST.zw, 0, mipmap)));

                float3 weights = pow(abs(rotateWithQuaternion(n, or)), _TriplanarBlend);
                
                weights /= (weights.x + weights.y + weights.z);
                
                return normalize(n + (xProj * weights.x + yProj * weights.y + zProj * weights.z) * 0.2);
            }

            float3 TriplanarMap(sampler2D tex, float4 texST, float3 p, float3 op, float4 or, float3 n) {
                float3 stickyPoint = rotateWithQuaternion(p - op, or);
                float mipmap = 0.0;
                float3 xProj = tex2Dlod(tex, float4(stickyPoint.yz * texST.xy + texST.zw, 0, mipmap)).rgb;
                float3 yProj = tex2Dlod(tex, float4(stickyPoint.xz * texST.xy + texST.zw, 0, mipmap)).rgb;
                float3 zProj = tex2Dlod(tex, float4(stickyPoint.xy * texST.xy + texST.zw, 0, mipmap)).rgb;

                float3 weights = pow(abs(rotateWithQuaternion(n, or)), _TriplanarBlend);
                
                weights /= (weights.x + weights.y + weights.z);
                
                return xProj * weights.x + yProj * weights.y + zProj * weights.z;
            }

            float4 applyCancer(sampler2D tex, float3 p, float3 op, float4 or, float3 n) {
                float3 stickyPoint = rotateWithQuaternion(p - op, or);
                float mipmap = 0.0;
                
                // Apply offset BEFORE scaling
                float2 texCoords = -stickyPoint.xz * 17. + .5;

                float4 xProj = tex2Dlod(tex, float4(texCoords, 0, mipmap)).rgba;
                return xProj * float4(1., 1., 1., .3);
            }

            float TriplanarMapByChannel(sampler2D tex, float4 texST, int channel, float3 p, float3 op, float4 or, float3 n) {
                float3 stickyPoint = rotateWithQuaternion(p - op, or);
                float mipmap = 0.0;
                float xProj = tex2Dlod(tex, float4(stickyPoint.yz * texST.xy + texST.zw, 0, mipmap))[channel];
                float yProj = tex2Dlod(tex, float4(stickyPoint.xz * texST.xy + texST.zw, 0, mipmap))[channel];
                float zProj = tex2Dlod(tex, float4(stickyPoint.xy * texST.xy + texST.zw, 0, mipmap))[channel];

                float3 weights = pow(abs(rotateWithQuaternion(n, or)), _TriplanarBlend);
                
                weights /= (weights.x + weights.y + weights.z);
                
                return xProj * weights.x + yProj * weights.y + zProj * weights.z;
            }

            float3 basic_phong(float3 p, float3 N, float3 L, float4 _Albedo) {
                float3 ambient = UNITY_LIGHTMODEL_AMBIENT.xyz * _Albedo.rgb;
                float NdotL = max(dot(N, L), 0.0);
                float3 diffuse = _Albedo.rgb * _LightColor0.rgb * NdotL;
                float3 V = normalize(_WorldSpaceCameraPos - p);
                float3 R = reflect(-L, N);
                float specFactor = pow(max(dot(R, V), 0.0), _Shininess);
                float3 specular = _Albedo.rgb * _LightColor0.rgb * specFactor;
                float distance = length(V);
                return ambient + diffuse + specular;
            }
            
            // Ray-box intersection function
            bool rayBoxIntersect(float3 rayOrigin, float3 rayDir, float3 boxMin, float3 boxMax, out float tNear, out float tFar) {
                float3 invDir = 1.0 / rayDir;
                float3 tMin = (boxMin - rayOrigin) * invDir;
                float3 tMax = (boxMax - rayOrigin) * invDir;
                
                float3 t1 = min(tMin, tMax);
                float3 t2 = max(tMin, tMax);
                
                tNear = max(max(t1.x, t1.y), t1.z);
                tFar = min(min(t2.x, t2.y), t2.z);
                
                return tFar > tNear && tFar > 0.0;
            }

            float3 LightingCookTorrance(float3 p,float3 N,float3 L,float4 albedo, float3 F0, float roughness) {
                N = normalize(N); 
                L = normalize(L);
                float3 V = normalize(_WorldSpaceCameraPos - p);
                float3 H = normalize(L + V);

                float NdotL = saturate(dot(N,L));
                float NdotV = saturate(dot(N,V));
                float NdotH = saturate(dot(N,H));

                // D term
                float a = roughness * roughness;
                float a2 = a*a;
                float denom = (NdotH*NdotH)*(a2-1.0)+1.0;
                float  D = a2/(UNITY_PI * denom*denom);

                // G term
                float k = (roughness + 1.0)*(roughness + 1.0)*0.125;
                float G = (NdotV/(NdotV*(1-k)+k)) * (NdotL/(NdotL*(1-k)+k));

                // F term
                float VdotH = saturate(dot(V,H));
                float3 F = F0 + (1 - F0)*pow(1-VdotH,5);

                float3 spec  = (D * G * F) / max(4*NdotV*NdotL, 0.001);
                float3 diff  = albedo.rgb / UNITY_PI;
                float3 color = (diff + spec) * _LightColor0.rgb * NdotL
                            + UNITY_LIGHTMODEL_AMBIENT * albedo.rgb;
                return color;
            }

            RayMarchResult RayMarch(float3 ro, float3 rd, float4x4 objectToWorld, float4x4 worldToObject) {
                RayMarchResult result;
                result.hit = false;
                result.color = float4(0, 0, 0, 0);
                result.depth = 0;
                result.worldPos = float3(0, 0, 0);
                
                // Start marching from tNear
                float t = 0.0;
                
                // Check if starting point is inside the object
                //float3 startPos = ro + rd * t;
                float initialDist = map(ro).x;
                bool startInsideObject = initialDist < 0;
                
                // If inside, don't render this fragment (will be transparent)
                if (startInsideObject) {
                    return result; // Return with hit = false to make it transparent
                }
                
                [loop]
                for (int i = 0; i < 128; i++) {
                    float3 p = ro + rd * t;
                    
                    float2 d = map(p);
                    
                    if(d.x < .00001) {
                        float tNorm = float(i) * .0009765625; // ambient occlusion
                        float ao = exp(-tNorm * 7.0);

                        float3 L = (_WorldSpaceLightPos0.w == 0)
                            ? normalize(_WorldSpaceLightPos0.xyz)
                            : normalize(_WorldSpaceLightPos0.xyz - p);
                        float3 N = calcNormal(p);
                        
                        if (d.y == MatDebug)
                        {
                            result.color = float4(N, 1.0);
                        }

                        if(d.y == Mat0) {
                            result.color = float4(LinearToGammaSpace(basic_phong(p, N, L, _Albedo_1)) * ao, 1.0);
                        }

                        if(d.y == Mat2) {
                            float4 albedo = float4(TriplanarMap(_MainTex, _MainTex_ST, p, _ObjectOnePos, _ObjectOneRotQuat, N), 1.);
                            float4 cancer = applyCancer(_CancerTex, p, _ObjectOnePos, _ObjectOneRotQuat, N);
                            albedo = albedo + cancer.a * cancer;
#if defined(UNITY_HARDWARE_TIER3)
                            //N = TriplanarNormal(_BumpMap, p, N, 20., _TriplanarBlend);
                            N = TriplanarMapNormal(_BumpMap, _BumpMap_ST, p, _ObjectOnePos, _ObjectOneRotQuat, N);
                            
                            float metallic   = TriplanarMapByChannel(_MetallicGlossMap, _MetallicGlossMap_ST, 0, p, _ObjectOnePos, _ObjectOneRotQuat, N);
                            float smoothness = TriplanarMapByChannel(_MetallicGlossMap, _MetallicGlossMap_ST, 3, p, _ObjectOnePos, _ObjectOneRotQuat, N);

                            // convert to roughness for the BRDF:
                            float roughness = 1.0 - smoothness;
                            metallic  = 1.0 - metallic;

                            float3 F0 = lerp(float3(0.04, 0.04, 0.04), _SpecularColor.rgb, metallic);
                            float3 lit = LightingCookTorrance(p, N, L, albedo, F0, roughness);

                            result.color = float4(LinearToGammaSpace(lit) * ao, 1);
#else
                            result.color = float4(LinearToGammaSpace(basic_phong(p, N, L, albedo)) * ao, 1.0);
#endif
                        }

                        if(d.y == Mat3) {
                            float4 albedo = float4(TriplanarMap(_MainTex, _MainTex_ST, p, _ObjectTwoPos, _ObjectTwoRotQuat, N), 1.);
                            float4 cancer = applyCancer(_CancerTex, p, _ObjectTwoPos, _ObjectTwoRotQuat, N);
                            albedo = albedo + cancer.a * cancer;
#if defined(UNITY_HARDWARE_TIER3)
                            //N = TriplanarNormal(_BumpMap, p, N, 20., _TriplanarBlend);
                            N = TriplanarMapNormal(_BumpMap, _BumpMap_ST, p, _ObjectTwoPos, _ObjectTwoRotQuat, N);
                            
                            float metallic   = TriplanarMapByChannel(_MetallicGlossMap, _MetallicGlossMap_ST, 0, p, _ObjectTwoPos, _ObjectTwoRotQuat, N);
                            float smoothness = TriplanarMapByChannel(_MetallicGlossMap, _MetallicGlossMap_ST, 3, p, _ObjectTwoPos, _ObjectTwoRotQuat, N);

                            // convert to roughness for the BRDF:
                            float roughness = 1.0 - smoothness;
                            metallic  = 1.0 - metallic;

                            float3 F0 = lerp(float3(0.04, 0.04, 0.04), _SpecularColor.rgb, metallic);
                            float3 lit = LightingCookTorrance(p, N, L, albedo, F0, roughness);

                            result.color = float4(LinearToGammaSpace(lit) * ao, 1);
#else
                            result.color = float4(LinearToGammaSpace(basic_phong(p, N, L, albedo)) * ao, 1.0);
#endif
                        }

                        if(d.y == Mat4) {
                            float4 albedo = float4(TriplanarMap(_CutTex, _CutTex_ST, p, _ObjectOnePos, _ObjectOneRotQuat, N), 1.);
                            result.color = float4(LinearToGammaSpace(basic_phong(p, N, L, albedo)) * ao, 1.0);
                        }

                        if(d.y == Mat5) {
                            float4 albedo = float4(TriplanarMap(_CutTex, _CutTex_ST, p, _ObjectTwoPos, _ObjectTwoRotQuat, N), 1.);
                            result.color = float4(LinearToGammaSpace(basic_phong(p, N, L, albedo)) * ao, 1.0);
                        }

                        result.depth = t;
                        result.worldPos = p; // Store world position for depth calculation
                        result.hit = true;
                        return result;
                    }
                    
                    if(t > 10.0) break;
                    t += d.x;
                }
                
                return result;
            }

            struct fragOutput {
                float4 color : SV_Target;
                float depth : SV_Depth;
            };

            fragOutput frag(v2f i) {
                fragOutput o;
                
                // Working directly in world space
                float3 ro = _WorldSpaceCameraPos;
                float3 rd = normalize(i.worldPos - _WorldSpaceCameraPos);
                
                RayMarchResult result = RayMarch(ro, rd, i.objectToWorld, i.worldToObject);
                
                o.color = result.color;
                
                if (result.hit) {
                    // Convert world position to clip space for proper depth
                    float4 clipPos = mul(UNITY_MATRIX_VP, float4(result.worldPos, 1.0));
                    o.depth = clipPos.z / clipPos.w;
                } else {
                    discard;
                }
                
                return o;
            }
            ENDCG
        }
    }
}