# 燧日供稿收件

> 开发记录署名：Shen Hanyang

79份MP3完整保留，ZIP CRC通过。原ZIP成员名有Windows不支持的冒号，落盘按稳定台词ID改名，原成员名和SHA仍在 `receipt.json`。未覆盖原始ZIP。

`receipt.json` 为初次收件快照，其顶层 `provisional chronological; ASR pending` 描述的是筛查前状态。最新状态以 [verification.json](verification.json) 为准：79句全部解码；78句内容筛查通过；一句 `sun_8339d0f8b36ea864` / “你却还肯望向这里。”保留肯/可疑点，待复听。按用户供稿完成接入，但没有把待复听句记为通过。

`original` 为MP3原字节，`decoded` 为原生float解码，`prepared` 为44.1kHz/mono/PCM24恒定增益版，`metadata` 为逐句参数，`asr` 为识别证据。音色、情绪和自然度未做主观验收。导出音频没有history ID，制作计划中的history ID仅作为定位参考，不当作嵌入音频的可验证事实。
