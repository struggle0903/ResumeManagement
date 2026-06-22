/**
 * 平台公共信息 GET /getCommonInfo
 * 一般用户角色权限
 */

import axios from 'axios'

const api = axios.create({ baseURL: '/api' })
api.interceptors.request.use((config) => {
  const token = localStorage.getItem('access_token')
  if (token) {
    config.headers.Authorization = `Bearer ${token}`
  }
  return config
})

export async function getCommonInfo() {
  const { data } = await api.get('/getCommonInfo')
  return data
}

/**
 * @param {unknown} res 接口原始响应
 * @returns {Record<string, unknown> | null}
 */
export function parseCommonInfo(res) {
  if (!res || typeof res !== 'object') return null
  const root = /** @type {Record<string, unknown>} */ (res)
  const payload = root.data ?? root.result ?? root
  if (!payload || typeof payload !== 'object') return null
  return /** @type {Record<string, unknown>} */ (payload)
}
