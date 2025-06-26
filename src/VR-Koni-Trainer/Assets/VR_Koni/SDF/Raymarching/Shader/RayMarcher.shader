Shader "Custom/RayMarcher_WorldSpace" {
    Properties {
        // Main material properties
        _Albedo_1("Primary Object Color", Color) = (.45, .37, .67, 1)
        _SpecularColor("Specular Color", Color) = (1, 1, 1, 1)
        _Shininess("Shininess", float) = 16
        _BlendValue("Cancer Blend Value", Range(0, 1)) = 0.5
        
        // Texture properties
        _MainTex("Albedo (RGB)", 2D) = "white" {}
        _BumpMap("Normal Map", 2D) = "bump" {}
        _CancerTex("Cancer Texture", 2D) = "cancer" {}
        _MetallicGlossMap("Metallic (R) + Smoothness (A)", 2D) = "white" {}
        _CutTex("Cut Albedo (RGB)", 2D) = "white" {}
        _TriplanarBlend("Blend Sharpness", Float) = 1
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
            #pragma hardware_tier_variants d3d11 vulkan
            #pragma multi_compile_fwdbase
            #pragma multi_compile_fwdadd
            #pragma multi_compile _ BOUNDING_SPHERE_OFF
            
            #include "UnityCG.cginc"
            #include "UnityLightingCommon.cginc"

            // Shape type constants for debug system
            #define SHAPE_TYPE_AMOUNT 3
            #define SHAPE_TYPE_SPHERE 0
            #define SHAPE_TYPE_BOX 1
            #define SHAPE_TYPE_SLING 2

            // Material IDs - organized by purpose
            static const float MAT_DEBUG = 0.0;
            static const float MAT_DEFAULT = 1.0;
            static const float MAT_KONI_PRIMARY = 2.0;
            static const float MAT_KONI_SECONDARY = 3.0;
            static const float MAT_CUT_PRIMARY = 4.0;
            static const float MAT_CUT_SECONDARY = 5.0;

            // Object transform properties
            float3 _ObjectOnePos;
            float4 _ObjectOneRotQuat;
            float3 _ObjectTwoPos;
            float4 _ObjectTwoRotQuat;

            // Material properties
            float4 _Albedo_1;
            float4 _SpecularColor;
            float _Shininess;
            float _BlendValue;

            // Texture properties
            sampler2D _MainTex;
            sampler2D _CancerTex;
            sampler2D _CutTex;
            float4 _MainTex_ST;
            float4 _CutTex_ST;
            float _TriplanarBlend;

            #if defined(UNITY_HARDWARE_TIER3)
            sampler2D _BumpMap;
            sampler2D _MetallicGlossMap;
            float4 _BumpMap_ST;
            float4 _MetallicGlossMap_ST;
            #endif

            // SDF volume texture and bounds
            sampler3D _SDFTexture;
            float3 _SDFVolumeMin;
            float3 _SDFVolumeMax;

            // Shape parameter structures
            struct SphereParams {
                float radius;
            };

            struct BoxParams {
                float3 halfDimensions;
            };

            struct SlingParams {
                float radius;
                float xScale;
                float boxHeight;
                float extrusionHeight;
            };

            struct KoniParams {
                float radius;
                float ySquish;
                float holeRadius;
                float blend;
                float invYSquish;
                float scaleFactor;
            };

            // Debug buffer declarations
            #if defined(SHADER_API_D3D11)
            StructuredBuffer<uint> _DebugShapeTypeIDsAmount;
            StructuredBuffer<float3> _DebugPositions;
            StructuredBuffer<float4> _DebugRotations;
            StructuredBuffer<float> _DebugMatIDs;
            StructuredBuffer<SphereParams> _DebugSphereParams;
            StructuredBuffer<BoxParams> _DebugBoxParams;
            StructuredBuffer<SlingParams> _DebugSlingParams;
            bool _DebugEnabled = false;
            #endif

            // Pre-computed Koni parameters for optimization
            KoniParams precomputeKoniParams(float radius, float ySquish, float holeRadius, float blend) {
                KoniParams result;
                result.radius = radius;
                result.ySquish = ySquish;
                result.holeRadius = holeRadius;
                result.blend = blend;
                result.invYSquish = 1.0 / ySquish;
                result.scaleFactor = min(1.0, ySquish);
                return result;
            }

            static const float MIN_HIT_DISTANCE = 0.0002;
            static const KoniParams PRECOMPUTED_KONI_PARAMS = precomputeKoniParams(0.0285, 0.75, 0.00275, 0.0075);
            static const SphereParams BOUNDING_SPHERE_PARAMS = {0.0285};

            // Vertex shader structures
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
                o.localPos = v.vertex.xyz;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.projPos = ComputeScreenPos(o.pos);
                COMPUTE_EYEDEPTH(o.projPos.z);
                
                o.objectToWorld = unity_ObjectToWorld;
                o.worldToObject = unity_WorldToObject;
                
                return o;
            }

            // Signed Distance Functions
            float sdSphere(float3 p, SphereParams params) {
                return length(p) - params.radius;
            }

            float sdBox(float3 p, BoxParams params) {
                float3 d = abs(p) - params.halfDimensions;
                return min(max(d.x, max(d.y, d.z)), 0.0) + length(max(d, 0.0));
            }

            float sdEllipse(float2 p, float2 ab) {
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
                float m = ab.x*p.x/l; float m2 = m*m; 
                float n = ab.y*p.y/l; float n2 = n*n; 
                float c = (m2+n2-1.0)/3.0; float c3 = c*c*c;
                float q = c3 + m2*n2*2.0;
                float d = c3 + m2*n2;
                float g = m + m*n2;
                float co;
                
                if(d < 0.0) {
                    float h = acos(q/c3)/3.0;
                    float s = cos(h);
                    float t = sin(h)*sqrt(3.0);
                    float rx = sqrt(-c*(s + t + 2.0) + m2);
                    float ry = sqrt(-c*(s - t + 2.0) + m2);
                    co = (ry+sign(l)*rx+abs(g)/(rx*ry)- m)/2.0;
                } else {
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

            float sdSling(float3 p, SlingParams params) {
                // PART 1: ELLIPSE (proper ellipse SDF, not squished circle)
                float absXScale = abs(params.xScale);
                float2 ellipseRadii = float2(params.radius * absXScale, params.radius);
                float ellipseSdf = sdEllipse(p.xy, ellipseRadii);
                float halfEllipseSdf = max(ellipseSdf, -p.y);
                
                // Extrude along z-axis
                float2 w1 = float2(halfEllipseSdf, abs(p.z) - params.extrusionHeight);
                float extrudedHalfEllipse = min(max(w1.x, w1.y), 0.0) + length(max(w1, 0.0));
                
                // PART 2: BOX UNDERNEATH
                float boxWidth = 2.0 * params.radius * absXScale;
                float2 boxSize = float2(boxWidth * 0.5, params.boxHeight + 0.0004);
                float3 boxPos = float3(p.x, p.y + boxSize.y - 0.0004, p.z);
                
                float2 d = abs(boxPos.xy) - boxSize;
                float boxSdf2D = length(max(d, 0.0)) + min(max(d.x, d.y), 0.0);
                
                // Extrude the box with the same height as the half-ellipse
                float2 w2 = float2(boxSdf2D, abs(p.z) - params.extrusionHeight);
                float extrudedBox = min(max(w2.x, w2.y), 0.0) + length(max(w2, 0.0));
                
                // Combine the two shapes (union)
                return min(extrudedHalfEllipse, extrudedBox);
            }

            float smoothMax(float a, float b, float k) {
                float h = max(k - abs(a - b), 0.0) / k;
                return max(a, b) + h * h * k * 0.25;
            }

            float sdKoni(float3 p, float radius, float ySquish, float holeRadius, float blend) {
                // Apply y-squish to the input position
                float3 squishP = p;
                squishP.y /= ySquish;
                
                // Basic hemisphere calculation with squished coordinates
                float basicDist = length(squishP) - radius;
                float hemisphereDist = max(basicDist, -squishP.y);
                float cylinderDist = length(squishP.xz) - holeRadius;
                hemisphereDist = smoothMax(hemisphereDist, -cylinderDist, blend);
                
                // Scale the distance to account for the y-squish transformation
                float scaleFactor = min(1.0, ySquish);
                return hemisphereDist * scaleFactor;
            }

            inline float sdKoniOptimized(float3 p, KoniParams params) {
                // Apply y-squish using pre-calculated inverse
                float3 squishP = p;
                squishP.y *= params.invYSquish;
                
                float basicDist = length(squishP) - params.radius;
                float hemisphereDist = max(basicDist, -squishP.y);
                float cylinderDist = length(squishP.xz) - params.holeRadius;
                hemisphereDist = smoothMax(hemisphereDist, -cylinderDist, params.blend);
                
                return hemisphereDist * params.scaleFactor;
            }

            inline float sampleSDFVolumeAnywhere(float3 p) {
                float3 volumeCenter = (_SDFVolumeMin + _SDFVolumeMax) * 0.5;
                float3 volumeExtents = (_SDFVolumeMax - _SDFVolumeMin) * 0.5;
                
                float3 d = abs(p - volumeCenter) - volumeExtents;
                float distToVolume = length(max(d, 0.0)) + min(max(d.x, max(d.y, d.z)), 0.0);
                
                if (distToVolume > 0.005) {
                    return max(distToVolume, 0.005);
                }
                
                float3 uv = (p - _SDFVolumeMin) / (_SDFVolumeMax - _SDFVolumeMin);
                //return tex3D(_SDFTexture, uv).r;
                return tex3Dlod(_SDFTexture, float4(uv, 4.0)).r;
            }

            // SDF operation functions
            inline float2 opUnion(float2 d1, float2 d2) {
                return (d1.x < d2.x) ? d1 : d2;
            }

            inline float2 opDifference(float2 d1, float2 d2) {
                return (-d1.x > d2.x) ? float2(-d1.x, d1.y) : d2;
            }

            inline float2 opIntersection(float2 d1, float2 d2) {
                return (d1.x > d2.x) ? d1 : d2;
            }

            // Utility functions
            inline float3 rotateWithQuaternion(float3 p, float4 q) {
                float3 v = float3(q.x, q.y, q.z);
                float s = q.w;
                return p + 2.0 * cross(cross(p, v) + s * p, v);
            }

            inline float4 getInverseRotation(float4 q) {
                return float4(-q.x, -q.y, -q.z, q.w);
            }

            // Main scene mapping function
            float2 map(float3 p) {
                // Transform points to object local spaces
                float3 koniOrigin = p - _ObjectOnePos;
                koniOrigin = rotateWithQuaternion(koniOrigin, _ObjectOneRotQuat);
                
                float3 slingOrigin = p - _ObjectTwoPos;
                slingOrigin = rotateWithQuaternion(slingOrigin, _ObjectTwoRotQuat);

                #ifndef BOUNDING_SPHERE_OFF
                float dSphereDist = sdSphere(koniOrigin, BOUNDING_SPHERE_PARAMS);
                float d2SphereDist = sdSphere(slingOrigin, BOUNDING_SPHERE_PARAMS);
                
                float2 d = float2(dSphereDist, MAT_DEFAULT);
                float2 d2 = float2(d2SphereDist, MAT_DEFAULT);

                if (dSphereDist <= MIN_HIT_DISTANCE) {
                    d = float2(sdKoniOptimized(koniOrigin, PRECOMPUTED_KONI_PARAMS), MAT_KONI_PRIMARY);
                }

                if (d2SphereDist <= MIN_HIT_DISTANCE) {
                    d2 = float2(sdKoniOptimized(slingOrigin, PRECOMPUTED_KONI_PARAMS), MAT_KONI_SECONDARY);
                }
                #else
                float2 d = float2(sdKoniOptimized(koniOrigin, PRECOMPUTED_KONI_PARAMS), MAT_KONI_PRIMARY);
                float2 d2 = float2(sdKoniOptimized(slingOrigin, PRECOMPUTED_KONI_PARAMS), MAT_KONI_SECONDARY);
                #endif
                
                // SDF volume operations
                #ifndef BOUNDING_SPHERE_OFF
                if (dSphereDist <= MIN_HIT_DISTANCE) {
                    float sdfValue = sampleSDFVolumeAnywhere(p);
                    d = opDifference(float2(sdfValue, MAT_CUT_PRIMARY), d);
                }
                
                if (d2SphereDist <= MIN_HIT_DISTANCE) {
                    float3 localPoint = rotateWithQuaternion(p - _ObjectTwoPos, _ObjectTwoRotQuat);
                    float3 transformedPoint = rotateWithQuaternion(localPoint, getInverseRotation(_ObjectOneRotQuat)) + _ObjectOnePos;
                    float transformedSdfValue = sampleSDFVolumeAnywhere(transformedPoint);
                    d2 = opIntersection(float2(transformedSdfValue, MAT_CUT_SECONDARY), d2);
                }
                #else
                float sdfValue = sampleSDFVolumeAnywhere(p);
                d = opDifference(float2(sdfValue, MAT_CUT_PRIMARY), d);
                
                float3 localPoint = rotateWithQuaternion(p - _ObjectTwoPos, _ObjectTwoRotQuat);
                float3 transformedPoint = rotateWithQuaternion(localPoint, getInverseRotation(_ObjectOneRotQuat)) + _ObjectOnePos;
                float transformedSdfValue = sampleSDFVolumeAnywhere(transformedPoint);
                d2 = opIntersection(float2(transformedSdfValue, MAT_CUT_SECONDARY), d2);
                #endif

                d = opUnion(d, d2);
                
                #if defined(SHADER_API_D3D11)
                // Debug shape rendering
                if (_DebugEnabled > 0.5) {
                    uint counter = 0;

                    for (uint i = 0; i < _DebugShapeTypeIDsAmount[SHAPE_TYPE_SPHERE]; i++) {
                        float3 pos = p - _DebugPositions[counter];
                        pos = rotateWithQuaternion(pos, _DebugRotations[counter]);
                        float dist = sdSphere(pos, _DebugSphereParams[i]);
                        float matID = _DebugMatIDs[counter];
                        d = opUnion(float2(dist, matID), d);
                        counter++;
                    }

                    for (uint i = 0; i < _DebugShapeTypeIDsAmount[SHAPE_TYPE_BOX]; i++) {
                        float3 pos = p - _DebugPositions[counter];
                        pos = rotateWithQuaternion(pos, _DebugRotations[counter]);
                        float dist = sdBox(pos, _DebugBoxParams[i]);
                        float matID = _DebugMatIDs[counter];
                        d = opUnion(float2(dist, matID), d);
                        counter++;
                    }

                    for (uint i = 0; i < _DebugShapeTypeIDsAmount[SHAPE_TYPE_SLING]; i++) {
                        float3 pos = p - _DebugPositions[counter];
                        pos = rotateWithQuaternion(pos, _DebugRotations[counter]);
                        float dist = sdSling(pos, _DebugSlingParams[i]);
                        float matID = _DebugMatIDs[counter];
                        d = opUnion(float2(dist, matID), d);
                        counter++;
                    }
                }
                #endif

                return d;
            }

            // Normal calculation using finite differences
            inline float3 calcNormal(float3 p) {
                const float h = 0.0001;
                const float2 k = float2(1., -1.);
                return normalize(
                    k.xyy * map(p + k.xyy*h).x + 
                    k.yyx * map(p + k.yyx*h).x + 
                    k.yxy * map(p + k.yxy*h).x + 
                    k.xxx * map(p + k.xxx*h).x
                );
            }

            // Ray marching result structure
            struct RayMarchResult {
                float4 color;
                float depth;
                bool hit;
                float3 worldPos;
            };

            // Texture sampling functions
            inline float3 unpackNormalMap(float4 c) {
                c.y = 1.0 - c.y;
                return normalize(2.0 * c.xyz - 1.0);
            }

            inline float3 triplanarMapNormal(sampler2D tex, float4 texST, float3 p, float3 objectPos, float4 objectRot, float3 n) {
                float3 stickyPoint = rotateWithQuaternion(p - objectPos, objectRot);
                float mipmap = 0.0;
                float3 xProj = unpackNormalMap(tex2Dlod(tex, float4(stickyPoint.yz * texST.xy + texST.zw, 0, mipmap)));
                float3 yProj = unpackNormalMap(tex2Dlod(tex, float4(stickyPoint.xz * texST.xy + texST.zw, 0, mipmap)));
                float3 zProj = unpackNormalMap(tex2Dlod(tex, float4(stickyPoint.xy * texST.xy + texST.zw, 0, mipmap)));

                float3 weights = pow(abs(rotateWithQuaternion(n, objectRot)), _TriplanarBlend);
                weights /= (weights.x + weights.y + weights.z);
                
                return normalize(n + (xProj * weights.x + yProj * weights.y + zProj * weights.z) * 0.2);
            }

            inline float3 triplanarMap(sampler2D tex, float4 texST, float3 p, float3 objectPos, float4 objectRot, float3 n) {
                float3 stickyPoint = rotateWithQuaternion(p - objectPos, objectRot);
                float mipmap = 0.0;
                float3 xProj = tex2Dlod(tex, float4(stickyPoint.yz * texST.xy + texST.zw, 0, mipmap)).rgb;
                float3 yProj = tex2Dlod(tex, float4(stickyPoint.xz * texST.xy + texST.zw, 0, mipmap)).rgb;
                float3 zProj = tex2Dlod(tex, float4(stickyPoint.xy * texST.xy + texST.zw, 0, mipmap)).rgb;

                float3 weights = pow(abs(rotateWithQuaternion(n, objectRot)), _TriplanarBlend);
                weights /= (weights.x + weights.y + weights.z);
                
                return xProj * weights.x + yProj * weights.y + zProj * weights.z;
            }

            inline float4 applyCancer(sampler2D tex, float3 p, float3 objectPos, float4 objectRot, float3 n) {
                float3 stickyPoint = rotateWithQuaternion(p - objectPos, objectRot);
                float mipmap = 0.0;
                float2 texCoords = -stickyPoint.xz * 17. + .5;
                float4 xProj = tex2Dlod(tex, float4(texCoords, 0, mipmap)).rgba;
                return xProj * float4(1., 1., 1., _BlendValue);
            }

            inline float triplanarMapByChannel(sampler2D tex, float4 texST, int channel, float3 p, float3 objectPos, float4 objectRot, float3 n) {
                float3 stickyPoint = rotateWithQuaternion(p - objectPos, objectRot);
                float mipmap = 0.0;
                float xProj = tex2Dlod(tex, float4(stickyPoint.yz * texST.xy + texST.zw, 0, mipmap))[channel];
                float yProj = tex2Dlod(tex, float4(stickyPoint.xz * texST.xy + texST.zw, 0, mipmap))[channel];
                float zProj = tex2Dlod(tex, float4(stickyPoint.xy * texST.xy + texST.zw, 0, mipmap))[channel];

                float3 weights = pow(abs(rotateWithQuaternion(n, objectRot)), _TriplanarBlend);
                weights /= (weights.x + weights.y + weights.z);
                
                return xProj * weights.x + yProj * weights.y + zProj * weights.z;
            }

            // Lighting functions
            inline float3 basicPhong(float3 p, float3 N, float3 L, float4 albedo) {
                float3 ambient = UNITY_LIGHTMODEL_AMBIENT.xyz * albedo.rgb;
                float NdotL = max(dot(N, L), 0.0);
                float3 diffuse = albedo.rgb * _LightColor0.rgb * NdotL;
                float3 V = normalize(_WorldSpaceCameraPos - p);
                float3 R = reflect(-L, N);
                float specFactor = pow(max(dot(R, V), 0.0), _Shininess);
                float3 specular = albedo.rgb * _LightColor0.rgb * specFactor;
                return ambient + diffuse + specular;
            }

            float3 lightingCookTorrance(float3 p, float3 N, float3 L, float4 albedo, float3 F0, float roughness) {
                N = normalize(N); 
                L = normalize(L);
                float3 V = normalize(_WorldSpaceCameraPos - p);
                float3 H = normalize(L + V);

                float NdotL = saturate(dot(N,L));
                float NdotV = saturate(dot(N,V));
                float NdotH = saturate(dot(N,H));

                // D term (GGX distribution)
                float a = roughness * roughness;
                float a2 = a*a;
                float denom = (NdotH*NdotH)*(a2-1.0)+1.0;
                float D = a2/(UNITY_PI * denom*denom);

                // G term (Smith masking function)
                float k = (roughness + 1.0)*(roughness + 1.0)*0.125;
                float G = (NdotV/(NdotV*(1-k)+k)) * (NdotL/(NdotL*(1-k)+k));

                // F term (Fresnel)
                float VdotH = saturate(dot(V,H));
                float3 F = F0 + (1 - F0)*pow(1-VdotH,5);

                float3 spec = (D * G * F) / max(4*NdotV*NdotL, 0.001);
                float3 diff = albedo.rgb / UNITY_PI;
                float3 color = (diff + spec) * _LightColor0.rgb * NdotL + UNITY_LIGHTMODEL_AMBIENT * albedo.rgb;
                return color;
            }

            // Main ray marching function
            RayMarchResult rayMarch(float3 ro, float3 rd, float4x4 objectToWorld, float4x4 worldToObject) {
                RayMarchResult result;
                result.hit = false;
                result.color = float4(0, 0, 0, 0);
                result.depth = 0;
                result.worldPos = float3(0, 0, 0);
                
                float t = 0.0;
                float initialDist = map(ro).x;
                bool startInsideObject = initialDist < 0;
                
                // Don't render if starting inside object
                if (startInsideObject) {
                    return result;
                }
                
                [loop]
                for (int i = 0; i < 48; i++) {
                    float3 p = ro + rd * t;
                    float2 d = map(p);
                    
                    if(d.x < MIN_HIT_DISTANCE) {
                        // Ambient occlusion based on step count
                        float tNorm = float(i) * .0009765625;
                        float ao = exp(-tNorm * 7.0);

                        // Light direction calculation
                        float3 L = (_WorldSpaceLightPos0.w == 0)
                            ? normalize(_WorldSpaceLightPos0.xyz)
                            : normalize(_WorldSpaceLightPos0.xyz - p);
                        float3 N = calcNormal(p);
                        
                        // Material-based shading
                        if (d.y == MAT_DEBUG) {
                            result.color = float4(N, 1.0);
                        }
                        else if(d.y == MAT_DEFAULT) {
                            result.color = float4(LinearToGammaSpace(basicPhong(p, N, L, _Albedo_1)) * ao, 1.0);
                        }
                        else if(d.y == MAT_KONI_PRIMARY) {
                            float4 albedo = float4(triplanarMap(_MainTex, _MainTex_ST, p, _ObjectOnePos, _ObjectOneRotQuat, N), 1.);
                            float4 cancer = applyCancer(_CancerTex, p, _ObjectOnePos, _ObjectOneRotQuat, N);
                            albedo = albedo + cancer.a * cancer;
                            
                            #if defined(UNITY_HARDWARE_TIER3)
                            N = triplanarMapNormal(_BumpMap, _BumpMap_ST, p, _ObjectOnePos, _ObjectOneRotQuat, N);
                            
                            float metallic = triplanarMapByChannel(_MetallicGlossMap, _MetallicGlossMap_ST, 0, p, _ObjectOnePos, _ObjectOneRotQuat, N);
                            float smoothness = triplanarMapByChannel(_MetallicGlossMap, _MetallicGlossMap_ST, 3, p, _ObjectOnePos, _ObjectOneRotQuat, N);
                            float roughness = 1.0 - smoothness;
                            metallic = 1.0 - metallic;

                            float3 F0 = lerp(float3(0.04, 0.04, 0.04), _SpecularColor.rgb, metallic);
                            float3 lit = lightingCookTorrance(p, N, L, albedo, F0, roughness);
                            result.color = float4(LinearToGammaSpace(lit) * ao, 1);
                            #else
                            result.color = float4(LinearToGammaSpace(basicPhong(p, N, L, albedo)) * ao, 1.0);
                            #endif
                        }
                        else if(d.y == MAT_KONI_SECONDARY) {
                            float4 albedo = float4(triplanarMap(_MainTex, _MainTex_ST, p, _ObjectTwoPos, _ObjectTwoRotQuat, N), 1.);
                            float4 cancer = applyCancer(_CancerTex, p, _ObjectTwoPos, _ObjectTwoRotQuat, N);
                            albedo = albedo + cancer.a * cancer;
                            
                            #if defined(UNITY_HARDWARE_TIER3)
                            N = triplanarMapNormal(_BumpMap, _BumpMap_ST, p, _ObjectTwoPos, _ObjectTwoRotQuat, N);
                            
                            float metallic = triplanarMapByChannel(_MetallicGlossMap, _MetallicGlossMap_ST, 0, p, _ObjectTwoPos, _ObjectTwoRotQuat, N);
                            float smoothness = triplanarMapByChannel(_MetallicGlossMap, _MetallicGlossMap_ST, 3, p, _ObjectTwoPos, _ObjectTwoRotQuat, N);
                            float roughness = 1.0 - smoothness;
                            metallic = 1.0 - metallic;

                            float3 F0 = lerp(float3(0.04, 0.04, 0.04), _SpecularColor.rgb, metallic);
                            float3 lit = lightingCookTorrance(p, N, L, albedo, F0, roughness);
                            result.color = float4(LinearToGammaSpace(lit) * ao, 1);
                            #else
                            result.color = float4(LinearToGammaSpace(basicPhong(p, N, L, albedo)) * ao, 1.0);
                            #endif
                        }
                        else if(d.y == MAT_CUT_PRIMARY) {
                            float4 albedo = float4(triplanarMap(_CutTex, _CutTex_ST, p, _ObjectOnePos, _ObjectOneRotQuat, N), 1.);
                            result.color = float4(LinearToGammaSpace(basicPhong(p, N, L, albedo)) * ao, 1.0);
                        }
                        else if(d.y == MAT_CUT_SECONDARY) {
                            float4 albedo = float4(triplanarMap(_CutTex, _CutTex_ST, p, _ObjectTwoPos, _ObjectTwoRotQuat, N), 1.);
                            result.color = float4(LinearToGammaSpace(basicPhong(p, N, L, albedo)) * ao, 1.0);
                        }

                        result.depth = t;
                        result.worldPos = p;
                        result.hit = true;
                        return result;
                    }
                    
                    if(t > 3.0) break;
                    t += d.x;
                }
                
                return result;
            }

            // Fragment shader output structure
            struct fragOutput {
                float4 color : SV_Target;
                float depth : SV_Depth;
            };

            fragOutput frag(v2f i) {
                fragOutput o;
                
                float3 ro = _WorldSpaceCameraPos;
                float3 rd = normalize(i.worldPos - _WorldSpaceCameraPos);
                
                RayMarchResult result = rayMarch(ro, rd, i.objectToWorld, i.worldToObject);
                
                o.color = result.color;
                
                if (result.hit) {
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