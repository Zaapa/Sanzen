using System.Collections.Generic;
using Godot;
using ShadowCastingSetting = Godot.GeometryInstance3D.ShadowCastingSetting;

namespace Sanzen.World;

/// <summary>
/// L'ombra intera di chi è in prima persona (SNZ-165, ARCHITETTURA §7.3): la testa del corpo si chiude nel collo, e con lei la sua ombra. Questo
/// scheletro gemello copia a ogni fotogramma la posa del corpo, testa compresa, e porta una copia di ogni mesh del corpo (pelle, vestiti, capelli,
/// barba) che fa solo ombra; intanto le mesh vere non ne fanno. I moduli sui socket (la faccia, le armi) restano come sono. Solo presentazione,
/// solo sul PC di chi gioca: agli altri arriva la pedina di sempre.
/// </summary>
public partial class HeadShadow : Skeleton3D
{
    public const string NodeName = "HeadShadow";

    // Dopo chi muove le ossa del corpo (le animazioni, l'arco, la camera): così l'ombra è quella di questo fotogramma.
    private const int AfterTheBody = 1000;

    // Ogni mesh del corpo, la sua copia e l'ombra che faceva prima.
    private readonly Dictionary<MeshInstance3D, (MeshInstance3D Copy, ShadowCastingSetting Was)> _meshes = [];
    private readonly List<MeshInstance3D> _gone = [];
    private Skeleton3D _body = null!;
    private int _head;

    /// <summary>Mette accanto allo scheletro <paramref name="body"/> il gemello che fa la sua ombra, con l'osso <paramref name="head"/> intero.</summary>
    public static HeadShadow Cast(Skeleton3D body, int head)
    {
        var shadow = new HeadShadow { Name = NodeName, _body = body, _head = head, ProcessPriority = AfterTheBody };
        body.GetParent().AddChild(shadow);
        shadow.Follow();
        return shadow;
    }

    /// <summary>Le mesh del corpo tornano a fare l'ombra di prima, e il gemello se ne va.</summary>
    public void Stop()
    {
        foreach (var (mesh, (_, was)) in _meshes)
        {
            if (IsInstanceValid(mesh))
            {
                mesh.CastShadow = was;
            }
        }

        _meshes.Clear();
        GetParent()?.RemoveChild(this);
        QueueFree();
    }

    public override void _Process(double delta) => Follow();

    private void Follow()
    {
        if (!IsInstanceValid(_body))
        {
            return;
        }

        var bones = _body.GetBoneCount();
        if (GetBoneCount() != bones)
        {
            // I capelli che cadono aggiungono le loro ossa: si rifà tutto.
            ClearBones();
            for (var bone = 0; bone < bones; bone++)
            {
                AddBone(_body.GetBoneName(bone));
            }

            for (var bone = 0; bone < bones; bone++)
            {
                SetBoneParent(bone, _body.GetBoneParent(bone));
                SetBoneRest(bone, _body.GetBoneRest(bone));
            }
        }

        for (var bone = 0; bone < bones; bone++)
        {
            SetBonePosePosition(bone, _body.GetBonePosePosition(bone));
            SetBonePoseRotation(bone, _body.GetBonePoseRotation(bone));
            SetBonePoseScale(bone, bone == _head ? _body.GetBoneRest(bone).Basis.Scale : _body.GetBonePoseScale(bone));
        }

        Transform = _body.Transform;
        FollowMeshes();
    }

    // Un vestito cambiato o tolto mentre si è dentro (in bottega ci si cambia) cambia anche l'ombra.
    private void FollowMeshes()
    {
        var count = _body.GetChildCount();
        for (var child = 0; child < count; child++)
        {
            if (_body.GetChild(child) is not MeshInstance3D mesh)
            {
                continue;
            }

            if (!_meshes.TryGetValue(mesh, out var known))
            {
                var copy = new MeshInstance3D { CastShadow = ShadowCastingSetting.ShadowsOnly };
                AddChild(copy);
                copy.Skeleton = new NodePath("..");
                known = (copy, mesh.CastShadow);
                _meshes.Add(mesh, known);
                mesh.CastShadow = ShadowCastingSetting.Off;
            }

            var shadow = known.Copy;
            if (shadow.Mesh != mesh.Mesh || shadow.Skin != mesh.Skin)
            {
                (shadow.Mesh, shadow.Skin, shadow.MaterialOverride) = (mesh.Mesh, mesh.Skin, mesh.MaterialOverride);
                for (var surface = 0; surface < mesh.GetSurfaceOverrideMaterialCount(); surface++)
                {
                    shadow.SetSurfaceOverrideMaterial(surface, mesh.GetSurfaceOverrideMaterial(surface));
                }
            }

            (shadow.Transform, shadow.Visible) = (mesh.Transform, mesh.Visible);
        }

        foreach (var mesh in _meshes.Keys)
        {
            if (!IsInstanceValid(mesh) || mesh.GetParent() != _body)
            {
                _gone.Add(mesh);
            }
        }

        foreach (var mesh in _gone)
        {
            _meshes.Remove(mesh, out var known);
            RemoveChild(known.Copy);
            known.Copy.QueueFree();
        }

        _gone.Clear();
    }
}
