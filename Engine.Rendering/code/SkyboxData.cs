namespace Engine.Rendering;

/// <summary>Данные кубической карты: 6 граней по <see cref="FaceSize"/>×<see cref="FaceSize"/> (порядок: +X,-X,+Y,-Y,+Z,-Z).</summary>
public sealed class SkyboxData
{
    public int FaceSize { get; }
    public TextureData[] Faces { get; }

    public SkyboxData(int faceSize, TextureData[] faces)
    {
        if (faces == null || faces.Length != 6)
            throw new ArgumentException("Кубическая карта требует ровно 6 граней.", nameof(faces));
        foreach (var face in faces)
            if (face.Width != faceSize || face.Height != faceSize)
                throw new ArgumentException("Все грани должны быть FaceSize×FaceSize.", nameof(faces));

        FaceSize = faceSize;
        Faces = faces;
    }
}
