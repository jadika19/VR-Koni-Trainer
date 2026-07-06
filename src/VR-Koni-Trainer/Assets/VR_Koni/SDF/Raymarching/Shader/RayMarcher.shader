Shader "Universal Render Pipeline/RayMarcher_WorldSpace" {
    Properties {
        // Settings
        [Toggle(USE_HIGH_QUALITY)] _UseHighQuality("PBR Rendering", Float) = 1
        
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

        _RenderFlags("Render Flags (useIndividual, obj1, obj2)", Vector) = (0, 1, 1, 0)
        
        // Space Warp
        [HideInInspector] _XRMotionVectorsPass("_XRMotionVectorsPass", Float) = 1.0
    }

    SubShader {
        Tags { 
            "RenderType" = "Opaque" 
            "Queue" = "Geometry"
            "RenderPipeline" = "UniversalPipeline"
        }
        
        Cull Off
        ZWrite On
        ZTest LEqual

        Pass {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 4.5
            
            // Single Pass Instanced support
            #pragma multi_compile_instancing
            #pragma multi_compile _ UNITY_STEREO_INSTANCING_ENABLED UNITY_STEREO_MULTIVIEW_ENABLED
            
            #pragma shader_feature_local USE_HIGH_QUALITY
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile _ _SHADOWS_SOFT
            #pragma multi_compile _ BOUNDING_SPHERE_OFF
            #pragma multi_compile_fog
            
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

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
            CBUFFER_START(UnityPerMaterial)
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
                float4 _MainTex_ST;
                float4 _CutTex_ST;
                float _TriplanarBlend;

                #if defined(USE_HIGH_QUALITY)
                float4 _BumpMap_ST;
                float4 _MetallicGlossMap_ST;
                #endif

                // SDF volume bounds and toggle
                float _SDFVolumeEnabled = 0;
                float3 _SDFVolumeMin;
                float3 _SDFVolumeMax;

                float3 _SDFCapturePos;      // ObjectOne's position when SDF was captured
                float4 _SDFCaptureRotQuat;  // ObjectOne's rotation when SDF was captured

                float3 _RenderFlags;
            CBUFFER_END

            // Texture declarations
            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            TEXTURE2D(_CancerTex);
            SAMPLER(sampler_CancerTex);
            TEXTURE2D(_CutTex);
            SAMPLER(sampler_CutTex);
            TEXTURE3D(_SDFTexture);
            SAMPLER(sampler_SDFTexture);

            #if defined(USE_HIGH_QUALITY)
            TEXTURE2D(_BumpMap);
            SAMPLER(sampler_BumpMap);
            TEXTURE2D(_MetallicGlossMap);
            SAMPLER(sampler_MetallicGlossMap);
            #endif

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
            #if defined(SHADER_API_D3D11) || defined(SHADER_API_METAL)
            StructuredBuffer<uint> _DebugShapeTypeIDsAmount;
            StructuredBuffer<float3> _DebugPositions;
            StructuredBuffer<float4> _DebugRotations;
            StructuredBuffer<float> _DebugMatIDs;
            StructuredBuffer<SphereParams> _DebugSphereParams;
            StructuredBuffer<BoxParams> _DebugBoxParams;
            StructuredBuffer<SlingParams> _DebugSlingParams;
            // Set via Shader.SetGlobalFloat — deliberately global, not a material
            // property: globals are independent of material instances and reach the
            // shader regardless of SRP batching
            float _SDFDebugActive;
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

            static const float MIN_HIT_DISTANCE = 0.0001;
            static const KoniParams PRECOMPUTED_KONI_PARAMS = precomputeKoniParams(0.0285, 0.75, 0.00275, 0.0075);
            // Increased bounding sphere slightly to account for blending/displacement
            static const SphereParams BOUNDING_SPHERE_PARAMS = {0.035}; 

            // Vertex shader structures
            struct Attributes {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 positionOS : TEXCOORD1;
                float4 screenPos : TEXCOORD2;
                float fogCoord : TEXCOORD3;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Attributes input) {
                Varyings output;
                
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                
                VertexPositionInputs vertexInput = GetVertexPositionInputs(input.positionOS.xyz);
                
                output.positionCS = vertexInput.positionCS;
                output.positionWS = vertexInput.positionWS;
                output.positionOS = input.positionOS.xyz;
                output.screenPos = ComputeScreenPos(vertexInput.positionCS);
                output.fogCoord = ComputeFogFactor(vertexInput.positionCS.z);
                
                return output;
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
                return SAMPLE_TEXTURE3D_LOD(_SDFTexture, sampler_SDFTexture, uv, 4.0).r;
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
                float2 d = float2(dSphereDist, MAT_DEFAULT);
                if (dSphereDist <= MIN_HIT_DISTANCE) {
                    d = float2(sdKoniOptimized(koniOrigin, PRECOMPUTED_KONI_PARAMS), MAT_KONI_PRIMARY);
                }
                
                float d2SphereDist = sdSphere(slingOrigin, BOUNDING_SPHERE_PARAMS);
                float2 d2 = float2(d2SphereDist, MAT_DEFAULT);
                if (_SDFVolumeEnabled > 0.5f) {
                    if (d2SphereDist <= MIN_HIT_DISTANCE) {
                        d2 = float2(sdKoniOptimized(slingOrigin, PRECOMPUTED_KONI_PARAMS), MAT_KONI_SECONDARY);
                    }
                }
                #else
                float2 d = float2(sdKoniOptimized(koniOrigin, PRECOMPUTED_KONI_PARAMS), MAT_KONI_PRIMARY);
                float2 d2 = float2(1e5, MAT_DEFAULT);
                if (_SDFVolumeEnabled > 0.5f) {
                    d2 = float2(sdKoniOptimized(slingOrigin, PRECOMPUTED_KONI_PARAMS), MAT_KONI_SECONDARY);
                }
                #endif
                
                // SDF volume operations
                if (_SDFVolumeEnabled > 0.5f) {
                    #ifndef BOUNDING_SPHERE_OFF
                    if (dSphereDist <= MIN_HIT_DISTANCE) {
                        // Transform current world point to ObjectOne's local space
                        float3 localPoint = rotateWithQuaternion(p - _ObjectOnePos, _ObjectOneRotQuat);
                        // Transform back to world space using the CAPTURE transform (where SDF was recorded)
                        float3 sdfSamplePoint = rotateWithQuaternion(localPoint, getInverseRotation(_SDFCaptureRotQuat)) + _SDFCapturePos;
                        float sdfValue = sampleSDFVolumeAnywhere(sdfSamplePoint);
                        d = opDifference(float2(sdfValue, MAT_CUT_PRIMARY), d);
                    }
                    
                    if (d2SphereDist <= MIN_HIT_DISTANCE) {
                        // Transform to ObjectTwo's local space
                        float3 localPoint = rotateWithQuaternion(p - _ObjectTwoPos, _ObjectTwoRotQuat);
                        // Transform to capture space
                        float3 transformedPoint = rotateWithQuaternion(localPoint, getInverseRotation(_SDFCaptureRotQuat)) + _SDFCapturePos;
                        float transformedSdfValue = sampleSDFVolumeAnywhere(transformedPoint);
                        d2 = opIntersection(float2(transformedSdfValue, MAT_CUT_SECONDARY), d2);
                    }
                    #else
                    // Transform current world point to ObjectOne's local space
                    float3 localPoint = rotateWithQuaternion(p - _ObjectOnePos, _ObjectOneRotQuat);
                    // Transform back to world space using the CAPTURE transform
                    float3 sdfSamplePoint = rotateWithQuaternion(localPoint, getInverseRotation(_SDFCaptureRotQuat)) + _SDFCapturePos;
                    float sdfValue = sampleSDFVolumeAnywhere(sdfSamplePoint);
                    d = opDifference(float2(sdfValue, MAT_CUT_PRIMARY), d);
                    
                    // Transform to ObjectTwo's local space
                    float3 localPoint2 = rotateWithQuaternion(p - _ObjectTwoPos, _ObjectTwoRotQuat);
                    // Transform to capture space
                    float3 transformedPoint = rotateWithQuaternion(localPoint2, getInverseRotation(_SDFCaptureRotQuat)) + _SDFCapturePos;
                    float transformedSdfValue = sampleSDFVolumeAnywhere(transformedPoint);
                    d2 = opIntersection(float2(transformedSdfValue, MAT_CUT_SECONDARY), d2);
                    #endif
                }

                if (_SDFVolumeEnabled > 0.5f)
                {
                    d = (_RenderFlags.x < 0.5)
                        ? opUnion(d, d2)
                        : (_RenderFlags.y > 0.5)
                            ? d
                            : d2;
                }
                
                #if defined(SHADER_API_D3D11) || defined(SHADER_API_METAL)
                // Debug shape rendering
                if (_SDFDebugActive > 0.5) {
                    uint counter = 0;

                    for (uint i = 0; i < _DebugShapeTypeIDsAmount[SHAPE_TYPE_SPHERE]; i++) {
                        float3 pos = p - _DebugPositions[counter];
                        pos = rotateWithQuaternion(pos, _DebugRotations[counter]);
                        float dist = sdSphere(pos, _DebugSphereParams[i]);
                        float matID = _DebugMatIDs[counter];
                        d = opUnion(float2(dist, matID), d);
                        counter++;
                    }

                    for (uint j = 0; j < _DebugShapeTypeIDsAmount[SHAPE_TYPE_BOX]; j++) {
                        float3 pos = p - _DebugPositions[counter];
                        pos = rotateWithQuaternion(pos, _DebugRotations[counter]);
                        float dist = sdBox(pos, _DebugBoxParams[j]);
                        float matID = _DebugMatIDs[counter];
                        d = opUnion(float2(dist, matID), d);
                        counter++;
                    }

                    for (uint k = 0; k < _DebugShapeTypeIDsAmount[SHAPE_TYPE_SLING]; k++) {
                        float3 pos = p - _DebugPositions[counter];
                        pos = rotateWithQuaternion(pos, _DebugRotations[counter]);
                        float dist = sdSling(pos, _DebugSlingParams[k]);
                        float matID = _DebugMatIDs[counter];
                        d = opUnion(float2(dist, matID), d);

                        // TEMP-DIAGNOSE: unübersehbare Markierungskugel (1,5 cm) an jeder
                        // Debug-Position, unabhängig von den Sling-Parametern. Wieder
                        // entfernen, sobald das Overlay verifiziert ist.
                        SphereParams marker;
                        marker.radius = 0.015;
                        d = opUnion(float2(sdSphere(pos, marker), matID), d);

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

            inline float3 triplanarMapNormal(TEXTURE2D_PARAM(tex, texSampler), float4 texST, float3 p, float3 objectPos, float4 objectRot, float3 n) {
                float3 stickyPoint = rotateWithQuaternion(p - objectPos, objectRot);
                float mipmap = 0.0;
                float3 xProj = unpackNormalMap(SAMPLE_TEXTURE2D_LOD(tex, texSampler, stickyPoint.yz * texST.xy + texST.zw, mipmap));
                float3 yProj = unpackNormalMap(SAMPLE_TEXTURE2D_LOD(tex, texSampler, stickyPoint.xz * texST.xy + texST.zw, mipmap));
                float3 zProj = unpackNormalMap(SAMPLE_TEXTURE2D_LOD(tex, texSampler, stickyPoint.xy * texST.xy + texST.zw, mipmap));

                float3 weights = pow(abs(rotateWithQuaternion(n, objectRot)), _TriplanarBlend);
                weights /= (weights.x + weights.y + weights.z);
                
                return normalize(n + (xProj * weights.x + yProj * weights.y + zProj * weights.z) * 0.2);
            }

            inline float3 triplanarMap(TEXTURE2D_PARAM(tex, texSampler), float4 texST, float3 p, float3 objectPos, float4 objectRot, float3 n) {
                float3 stickyPoint = rotateWithQuaternion(p - objectPos, objectRot);
                float mipmap = 0.0;
                float3 xProj = SAMPLE_TEXTURE2D_LOD(tex, texSampler, stickyPoint.yz * texST.xy + texST.zw, mipmap).rgb;
                float3 yProj = SAMPLE_TEXTURE2D_LOD(tex, texSampler, stickyPoint.xz * texST.xy + texST.zw, mipmap).rgb;
                float3 zProj = SAMPLE_TEXTURE2D_LOD(tex, texSampler, stickyPoint.xy * texST.xy + texST.zw, mipmap).rgb;

                float3 weights = pow(abs(rotateWithQuaternion(n, objectRot)), _TriplanarBlend);
                weights /= (weights.x + weights.y + weights.z);
                
                return xProj * weights.x + yProj * weights.y + zProj * weights.z;
            }
            
            inline float4 triplanarMapRGBA(TEXTURE2D_PARAM(tex, texSampler), float4 texST, float3 p, float3 objectPos, float4 objectRot, float3 n) {
                float3 stickyPoint = rotateWithQuaternion(p - objectPos, objectRot);
                float mipmap = 0.0;
                float4 xProj = SAMPLE_TEXTURE2D_LOD(tex, texSampler, stickyPoint.yz * texST.xy + texST.zw, mipmap);
                float4 yProj = SAMPLE_TEXTURE2D_LOD(tex, texSampler, stickyPoint.xz * texST.xy + texST.zw, mipmap);
                float4 zProj = SAMPLE_TEXTURE2D_LOD(tex, texSampler, stickyPoint.xy * texST.xy + texST.zw, mipmap);

                float3 weights = pow(abs(rotateWithQuaternion(n, objectRot)), _TriplanarBlend);
                weights /= (weights.x + weights.y + weights.z);
                
                return xProj * weights.x + yProj * weights.y + zProj * weights.z;
            }

            inline float4 applyCancer(TEXTURE2D_PARAM(tex, texSampler), float3 p, float3 objectPos, float4 objectRot, float3 n) {
                float3 stickyPoint = rotateWithQuaternion(p - objectPos, objectRot);
                float mipmap = 0.0;
                float2 texCoords = -stickyPoint.xz * 17. + .5;
                float4 xProj = SAMPLE_TEXTURE2D_LOD(tex, texSampler, texCoords, mipmap).rgba;
                return xProj * float4(1., 1., 1., _BlendValue);
            }

            // Lighting functions
            inline float3 basicPhong(float3 p, float3 N, float3 L, float4 albedo) {
                Light mainLight = GetMainLight();
                float3 ambient = SampleSH(N) * albedo.rgb;
                float NdotL = max(dot(N, L), 0.0);
                float3 diffuse = albedo.rgb * mainLight.color * NdotL;
                float3 V = normalize(GetCameraPositionWS() - p);
                float3 R = reflect(-L, N);
                float specFactor = pow(max(dot(R, V), 0.0), _Shininess);
                float3 specular = albedo.rgb * mainLight.color * specFactor;
                return (ambient + diffuse + specular) * 1.2;
            }

            float3 lightingCookTorrance(float3 p, float3 N, float3 L, float4 albedo, float3 F0, float roughness) {
                Light mainLight = GetMainLight();
                N = normalize(N); 
                L = normalize(L);
                float3 V = normalize(GetCameraPositionWS() - p);
                float3 H = normalize(L + V);

                float NdotL = saturate(dot(N,L));
                float NdotV = saturate(dot(N,V));
                float NdotH = saturate(dot(N,H));

                // D term (GGX distribution)
                float a = roughness * roughness;
                float a2 = a*a;
                float denom = (NdotH*NdotH)*(a2-1.0)+1.0;
                float D = a2/(PI * denom*denom);

                // G term (Smith masking function)
                float k = (roughness + 1.0)*(roughness + 1.0)*0.125;
                float G = (NdotV/(NdotV*(1-k)+k)) * (NdotL/(NdotL*(1-k)+k));

                // F term (Fresnel)
                float VdotH = saturate(dot(V,H));
                float3 F = F0 + (1 - F0)*pow(1-VdotH,5);

                float3 spec = (D * G * F) / max(4*NdotV*NdotL, 0.001);
                float3 diff = albedo.rgb;
                float3 ambient = SampleSH(N);
                float3 color = (diff + spec) * mainLight.color * NdotL + ambient * albedo.rgb;
                return color * 1.2;
            }
            
            // Returns x = dist to entry, y = dist to exit. If no hit, x > y.
            float2 intersectSphere(float3 ro, float3 rd, float3 sphereCenter, float sphereRadius) {
                float3 oc = ro - sphereCenter;
                float b = dot(oc, rd);
                float c = dot(oc, oc) - sphereRadius * sphereRadius;
                float h = b * b - c;
                if(h < 0.0) return float2(1e5, -1e5); // No intersection
                h = sqrt(h);
                return float2(-b - h, -b + h);
            }

            // Main ray marching function - now accepts camera position for stereo support
            RayMarchResult rayMarch(float3 ro, float3 rd) {
                RayMarchResult result;
                result.hit = false;
                result.color = float4(0, 0, 0, 0);
                result.depth = 0;
                result.worldPos = float3(0, 0, 0);
                
                // Check intersection with Object 1 Bounding Sphere
                float2 hit1 = intersectSphere(ro, rd, _ObjectOnePos, BOUNDING_SPHERE_PARAMS.radius);
                // Check intersection with Object 2 Bounding Sphere
                float2 hit2 = intersectSphere(ro, rd, _ObjectTwoPos, BOUNDING_SPHERE_PARAMS.radius);

                // Find the earliest entry point and the latest exit point
                float tStart = min(hit1.x, hit2.x);
                float tEnd = max(hit1.y, hit2.y);

                #if defined(SHADER_API_D3D11) || defined(SHADER_API_METAL)
                if (_SDFDebugActive > 0.5) {
                    // Debug shapes can be anywhere (e.g. slings on the table), not just
                    // inside the koni bounding spheres — march the full visible range
                    tStart = 0.0;
                    tEnd = 3.0;
                }
                #endif

                // If tStart is huge, we hit nothing.
                // Also ensure tStart is not behind the camera (0.0)
                tStart = max(0.0, tStart);

                // If we missed everything or the objects are behind us
                if (tStart > tEnd || tStart > 3.0) {
                     return result;
                }

                // Jump the ray directly to the surface of the first bounding sphere
                float t = tStart;
                
                Light mainLight = GetMainLight();
                
                // 64 iterations is plenty when we skip empty space
                [loop]
                for (int i = 0; i < 64; i++) {
                    if(t > tEnd) break;

                    float3 p = ro + rd * t;
                    float2 d = map(p);
                    
                    if(d.x < MIN_HIT_DISTANCE) {
                        // Ambient occlusion based on step count
                        float tNorm = float(i) * .0009765625;
                        float ao = exp(-tNorm * 7.0);

                        // Light direction calculation
                        float3 L = mainLight.direction;
                        float3 N = calcNormal(p);
                        
                        // Material-based shading
                        if (d.y == MAT_DEBUG) {
                            // Bright green, view-angle shaded. Raw normals as color
                            // (float4(N,1)) rendered near-black from most angles.
                            float debugShade = 0.4 + 0.6 * abs(dot(N, rd));
                            result.color = float4(0.05 * debugShade, 1.0 * debugShade, 0.15 * debugShade, 1.0);
                        }
                        else if(d.y == MAT_DEFAULT) {
                            result.color = float4(basicPhong(p, N, L, _Albedo_1) * ao, 1.0);
                        }
                        else if(d.y == MAT_KONI_PRIMARY) {
                            float4 albedo = float4(triplanarMap(TEXTURE2D_ARGS(_MainTex, sampler_MainTex), _MainTex_ST, p, _ObjectOnePos, _ObjectOneRotQuat, N), 1.);
                            float4 cancer = applyCancer(TEXTURE2D_ARGS(_CancerTex, sampler_CancerTex), p, _ObjectOnePos, _ObjectOneRotQuat, N);
                            albedo = albedo + cancer.a * cancer;
                            
                            #if defined(USE_HIGH_QUALITY)
                            N = triplanarMapNormal(TEXTURE2D_ARGS(_BumpMap, sampler_BumpMap), _BumpMap_ST, p, _ObjectOnePos, _ObjectOneRotQuat, N);
                            
                            // OPTIMIZATION: Sample texture once for both Metallic (R) and Smoothness (A)
                            float4 metallicSmoothness = triplanarMapRGBA(TEXTURE2D_ARGS(_MetallicGlossMap, sampler_MetallicGlossMap), _MetallicGlossMap_ST, p, _ObjectOnePos, _ObjectOneRotQuat, N);
                            float metallic = 1.0 - metallicSmoothness.r;
                            float smoothness = metallicSmoothness.a;
                            float roughness = 1.0 - smoothness;

                            float3 F0 = lerp(float3(0.04, 0.04, 0.04), _SpecularColor.rgb, metallic);
                            float3 lit = lightingCookTorrance(p, N, L, albedo, F0, roughness);
                            result.color = float4(lit * ao, 1);
                            #else
                            result.color = float4(basicPhong(p, N, L, albedo) * ao, 1.0);
                            #endif
                        }
                        else if(d.y == MAT_KONI_SECONDARY) {
                            float4 albedo = float4(triplanarMap(TEXTURE2D_ARGS(_MainTex, sampler_MainTex), _MainTex_ST, p, _ObjectTwoPos, _ObjectTwoRotQuat, N), 1.);
                            float4 cancer = applyCancer(TEXTURE2D_ARGS(_CancerTex, sampler_CancerTex), p, _ObjectTwoPos, _ObjectTwoRotQuat, N);
                            albedo = albedo + cancer.a * cancer;
                            
                            #if defined(USE_HIGH_QUALITY)
                            N = triplanarMapNormal(TEXTURE2D_ARGS(_BumpMap, sampler_BumpMap), _BumpMap_ST, p, _ObjectTwoPos, _ObjectTwoRotQuat, N);
                            
                            // OPTIMIZATION: Sample texture once for both Metallic (R) and Smoothness (A)
                            float4 metallicSmoothness = triplanarMapRGBA(TEXTURE2D_ARGS(_MetallicGlossMap, sampler_MetallicGlossMap), _MetallicGlossMap_ST, p, _ObjectTwoPos, _ObjectTwoRotQuat, N);
                            float metallic = 1.0 - metallicSmoothness.r;
                            float smoothness = metallicSmoothness.a;
                            float roughness = 1.0 - smoothness;

                            float3 F0 = lerp(float3(0.04, 0.04, 0.04), _SpecularColor.rgb, metallic);
                            float3 lit = lightingCookTorrance(p, N, L, albedo, F0, roughness);
                            result.color = float4(lit * ao, 1);
                            #else
                            result.color = float4(basicPhong(p, N, L, albedo) * ao, 1.0);
                            #endif
                        }
                        else if(d.y == MAT_CUT_PRIMARY) {
                            float4 albedo = float4(triplanarMap(TEXTURE2D_ARGS(_CutTex, sampler_CutTex), _CutTex_ST, p, _ObjectOnePos, _ObjectOneRotQuat, N), 1.);
                            result.color = float4(basicPhong(p, N, L, albedo) * ao, 1.0);
                        }
                        else if(d.y == MAT_CUT_SECONDARY) {
                            float4 albedo = float4(triplanarMap(TEXTURE2D_ARGS(_CutTex, sampler_CutTex), _CutTex_ST, p, _ObjectTwoPos, _ObjectTwoRotQuat, N), 1.);
                            result.color = float4(basicPhong(p, N, L, albedo) * ao, 1.0);
                        }

                        #if defined(SHADER_API_D3D11) || defined(SHADER_API_METAL)
                        // TEMP-DIAGNOSE: solange Debug aktiv ist, ALLES leicht grün tönen.
                        // Sieht man die Tönung auf der Koni, kommt das Flag im Shader an;
                        // sieht man sie nicht, bricht die Kette davor ab.
                        if (_SDFDebugActive > 0.5) {
                            result.color.rgb = lerp(result.color.rgb, float3(0.0, 1.0, 0.0), 0.35);
                        }
                        #endif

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
            struct FragOutput {
                float4 color : SV_Target;
                float depth : SV_Depth;
            };

            FragOutput frag(Varyings input) {
                FragOutput output;
                
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                
                // Use stereo-aware camera position
                float3 ro = GetCameraPositionWS();
                float3 rd = normalize(input.positionWS - ro);
                
                RayMarchResult result = rayMarch(ro, rd);
                
                output.color = result.color;
                
                if (result.hit) {
                    float4 clipPos = TransformWorldToHClip(result.worldPos);
                    output.depth = clipPos.z / clipPos.w;
                    
                    // Apply fog
                    output.color.rgb = MixFog(output.color.rgb, input.fogCoord);
                } else {
                    discard;
                }
                
                return output;
            }
            ENDHLSL
        }
        
        // Shadow caster pass
        Pass {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            
            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull Off

            HLSLPROGRAM
            #pragma vertex ShadowPassVertex
            #pragma fragment ShadowPassFragment
            #pragma target 4.5
            
            // Single Pass Instanced support for shadows
            #pragma multi_compile_instancing
            #pragma multi_compile _ UNITY_STEREO_INSTANCING_ENABLED UNITY_STEREO_MULTIVIEW_ENABLED

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings {
                float4 positionCS : SV_POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            float3 _LightDirection;

            Varyings ShadowPassVertex(Attributes input) {
                Varyings output;
                
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(input.normalOS);
                
                output.positionCS = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, _LightDirection));
                
                #if UNITY_REVERSED_Z
                    output.positionCS.z = min(output.positionCS.z, output.positionCS.w * UNITY_NEAR_CLIP_VALUE);
                #else
                    output.positionCS.z = max(output.positionCS.z, output.positionCS.w * UNITY_NEAR_CLIP_VALUE);
                #endif
                
                return output;
            }

            half4 ShadowPassFragment(Varyings input) : SV_TARGET {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                return 0;
            }
            ENDHLSL
        }
        
        // Depth only pass
        Pass {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }

            ZWrite On
            ColorMask 0
            Cull Off

            HLSLPROGRAM
            #pragma vertex DepthOnlyVertex
            #pragma fragment DepthOnlyFragment
            #pragma target 4.5
            
            // Single Pass Instanced support for depth
            #pragma multi_compile_instancing
            #pragma multi_compile _ UNITY_STEREO_INSTANCING_ENABLED UNITY_STEREO_MULTIVIEW_ENABLED

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes {
                float4 position : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings {
                float4 positionCS : SV_POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings DepthOnlyVertex(Attributes input) {
                Varyings output;
                
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                
                output.positionCS = TransformObjectToHClip(input.position.xyz);
                return output;
            }

            half4 DepthOnlyFragment(Varyings input) : SV_TARGET {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                return 0;
            }
            ENDHLSL
        }

        // Space Warp pass
        Pass
        {
                Name "XRMotionVectors"
                Tags { "LightMode" = "XRMotionVectors" }
                ColorMask RGBA

                // Stencil write for obj motion pixels
                Stencil
                {
                WriteMask 1
                        Ref 1
                        Comp Always
                        Pass Replace
                }

                HLSLPROGRAM
                #pragma shader_feature_local _ALPHATEST_ON
                #pragma multi_compile _ LOD_FADE_CROSSFADE
                #pragma shader_feature_local_vertex _ADD_PRECOMPUTED_VELOCITY
                #define APPLICATION_SPACE_WARP_MOTION 1

                #include "Packages/com.unity.render-pipelines.universal/Shaders/BakedLitInput.hlsl"
                #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/ObjectMotionVectors.hlsl"
                ENDHLSL
          }
    }
    
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}