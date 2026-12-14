namespace Engine.SceneGraph;

/// <summary>
/// Локальные позиция/поворот/масштаб и иерархия сцены.
/// Поворот задаётся Euler-углами в радианах (Yaw — Y, Pitch — X, Roll — Z).
/// Матрицы в row-major конвенции System.Numerics: world = local * parent.World.
/// </summary>
public class Transform
{
    private readonly List<Transform> _children = new();

    public Vector3 Position = Vector3.Zero;
    public Vector3 Rotation = Vector3.Zero;
    public Vector3 Scale = Vector3.One;

    public GameObject Owner { get; internal set; } = null!;
    public Transform? Parent { get; private set; }
    public IReadOnlyList<Transform> Children => _children;

    public Matrix4x4 LocalMatrix
    {
        get
        {
            var rotation = Quaternion.CreateFromYawPitchRoll(Rotation.Y, Rotation.X, Rotation.Z);
            return Matrix4x4.CreateScale(Scale)
                 * Matrix4x4.CreateFromQuaternion(rotation)
                 * Matrix4x4.CreateTranslation(Position);
        }
    }

    public Matrix4x4 WorldMatrix => Parent == null ? LocalMatrix : LocalMatrix * Parent.WorldMatrix;

    public GameObject? ParentObject => Parent?.Owner;

    public IEnumerable<GameObject> ChildObjects => _children.Select(c => c.Owner);

    public void SetParent(Transform? parent)
    {
        if (parent == this || Parent == parent)
            return;

        // Защита от циклов: нельзя сделать родителем своего потомка
        for (var p = parent; p != null; p = p.Parent)
            if (p == this)
                return;

        Parent?._children.Remove(this);
        Parent = parent;
        parent?._children.Add(this);
    }
}

