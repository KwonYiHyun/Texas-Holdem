START ../../PacketGenerator/bin/PacketGenerator.exe ../../PacketGenerator/PDL.xml
XCOPY /Y GenPackets.cs "../../DummyClient/Packet"
XCOPY /Y GenPackets.cs "../../../../2022-gachon-holdem-client/Assets/Scripts/Server/Packet"
XCOPY /Y GenPackets.cs "../../Server/Packet"

XCOPY /Y ClientPacketManager.cs "../../DummyClient/Packet"
XCOPY /Y ClientPacketManager.cs "../../../../2022-gachon-holdem-client/Assets/Scripts/Server/Packet"
XCOPY /Y ServerPacketManager.cs "../../Server/Packet"