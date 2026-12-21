using UnityEngine;
namespace SLZ.Marrow {
 public sealed class Seat : MonoBehaviour {
  public Rigidbody seatRb;
  public Transform footLf, footRt;
  public Vector3 minSeatBounds, maxSeatBounds;
  public bool frontIngress, leftIngress, rightIngress, blockUnseatAction;
  public Vector4 spineRom;
  public enum AxisAssignment { LeanFwdBack, LeanLeftRight, TurnLeftRight, UpDownInSeat, None }
  public AxisAssignment primaryUpDown, primaryLeftRight, secondaryUpDown, secondaryLeftRight;
 }
}
