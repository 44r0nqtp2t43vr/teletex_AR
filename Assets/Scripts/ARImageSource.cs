using System.Collections;
using UnityEngine;

namespace Mediapipe.Unity.Sample
{
    public class ARImageSource : ImageSource
    {
        private int _width;
        private int _height;

        public ARImageSource(int width, int height)
        {
            _width = width;
            _height = height;
            resolution = new ResolutionStruct(width, height, 30);
        }

        public static ARImageSource Create(int width, int height)
        {
            return new ARImageSource(width, height);
        }

        public override string sourceName => "AR Camera";
        public override string[] sourceCandidateNames => new[] { "AR Camera" };
        public override ResolutionStruct[] availableResolutions =>
            new[] { new ResolutionStruct(_width, _height, 30) };

        public override bool isPrepared => true;
        public override bool isPlaying => true;

        // AR back camera is landscape sensor, portrait display
        public override bool isVerticallyFlipped => false;
        public override bool isFrontFacing => true;
        public override RotationAngle rotation => RotationAngle.Rotation90;

        public override Texture GetCurrentTexture() => null;
        public override void SelectSource(int sourceId) { }
        public override IEnumerator Play() { yield break; }
        public override IEnumerator Resume() { yield break; }
        public override void Pause() { }
        public override void Stop() { }
    }
}